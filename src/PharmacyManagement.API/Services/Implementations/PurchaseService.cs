using System.Data;
using Microsoft.EntityFrameworkCore;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Purchases;
using PharmacyManagement.API.Enums;
using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Models;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Services.Implementations;

public sealed class PurchaseService(
    ApplicationDbContext dbContext,
    IAuditLogService auditLogService,
    TimeProvider timeProvider) : IPurchaseService
{
    public static decimal CalculateEffectiveUnitCost(int paidQuantity, int freeQuantity, decimal unitCost)
    {
        var totalQuantity = paidQuantity + freeQuantity;
        if (totalQuantity <= 0)
        {
            return 0m;
        }

        // ARCHITECTURAL INTENT: FreeQuantity increases physical batch stock; spreading paid line cost
        // across (Quantity + FreeQuantity) keeps Inventory Valuation and COGS reconciled with purchase cost.
        return Math.Round((paidQuantity * unitCost) / totalQuantity, 4, MidpointRounding.AwayFromZero);
    }

    public async Task<PurchaseDetailResponse> CreatePurchaseAsync(
        CreatePurchaseRequest request,
        string userId,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            throw new BadRequestException("At least one purchase item is required.");
        }

        var supplierExists = await dbContext.Suppliers
            .AsNoTracking()
            .AnyAsync(s => s.Id == request.SupplierId && s.IsActive, cancellationToken);

        if (!supplierExists)
        {
            throw new BadRequestException($"Active Supplier with ID {request.SupplierId} was not found.");
        }

        var medicineIds = request.Items.Select(i => i.MedicineId).Distinct().ToList();
        var medicines = await dbContext.Medicines
            .AsNoTracking()
            .Where(m => medicineIds.Contains(m.Id))
            .Select(m => new { m.Id, m.Name, m.IsActive })
            .ToDictionaryAsync(m => m.Id, cancellationToken);

        foreach (var item in request.Items)
        {
            if (!medicines.TryGetValue(item.MedicineId, out var med))
            {
                throw new BadRequestException($"Medicine with ID {item.MedicineId} was not found.");
            }

            if (!med.IsActive)
            {
                throw new UnprocessableEntityException($"Inactive medicine '{med.Name}' (ID {med.Id}) cannot be purchased.");
            }
        }

        decimal subTotal = 0m;
        var purchaseItems = new List<PurchaseItem>(request.Items.Count);

        foreach (var item in request.Items)
        {
            var lineTotal = Math.Round(item.Quantity * item.UnitCost, 2, MidpointRounding.AwayFromZero);
            subTotal += lineTotal;

            purchaseItems.Add(new PurchaseItem
            {
                MedicineId = item.MedicineId,
                BatchNumber = item.BatchNumber.Trim(),
                Quantity = item.Quantity,
                FreeQuantity = item.FreeQuantity,
                UnitCost = item.UnitCost,
                SellingPrice = item.SellingPrice,
                ManufacturingDate = item.ManufacturingDate,
                ExpiryDate = item.ExpiryDate
            });
        }

        var discount = Math.Round(request.DiscountAmount, 2, MidpointRounding.AwayFromZero);
        var tax = Math.Round(request.TaxAmount, 2, MidpointRounding.AwayFromZero);

        if (discount > subTotal)
        {
            throw new UnprocessableEntityException("Purchase discount cannot exceed subtotal.");
        }

        var grandTotal = subTotal - discount + tax;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var purchase = new Purchase
        {
            InvoiceNumber = $"TMP-{Guid.NewGuid():N}"[..24],
            SupplierId = request.SupplierId,
            SupplierInvoiceNumber = request.SupplierInvoiceNumber.Trim(),
            PurchaseDate = request.PurchaseDate,
            SubTotal = subTotal,
            DiscountAmount = discount,
            TaxAmount = tax,
            GrandTotal = grandTotal,
            PaidAmount = 0m,
            Status = PurchaseStatus.Draft,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedBy = userId,
            CreatedAt = utcNow,
            Items = purchaseItems
        };

        dbContext.Purchases.Add(purchase);
        await dbContext.SaveChangesAsync(cancellationToken);

        purchase.InvoiceNumber = $"PUR-{utcNow:yyyy}-{purchase.Id:D4}";
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.LogAsync(
            userId,
            "PurchaseDraftCreated",
            "Purchase",
            purchase.Id.ToString(),
            $"Created draft purchase {purchase.InvoiceNumber} for supplier {purchase.SupplierId}, GrandTotal={grandTotal:F2}.",
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return await GetPurchaseByIdAsync(purchase.Id, cancellationToken);
    }

    public async Task<PagedResponse<PurchaseSummaryResponse>> GetPurchasesAsync(
        PurchaseQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Purchases.AsNoTracking();

        if (queryParameters.SupplierId.HasValue)
        {
            query = query.Where(p => p.SupplierId == queryParameters.SupplierId.Value);
        }

        if (queryParameters.Status.HasValue)
        {
            query = query.Where(p => p.Status == queryParameters.Status.Value);
        }

        if (queryParameters.FromDate.HasValue)
        {
            query = query.Where(p => p.PurchaseDate >= queryParameters.FromDate.Value);
        }

        if (queryParameters.ToDate.HasValue)
        {
            query = query.Where(p => p.PurchaseDate <= queryParameters.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(p =>
                p.InvoiceNumber.ToLower().Contains(term) ||
                p.SupplierInvoiceNumber.ToLower().Contains(term) ||
                (p.GrnNumber != null && p.GrnNumber.ToLower().Contains(term)) ||
                p.Supplier.Name.ToLower().Contains(term));
        }

        query = query.OrderByDescending(p => p.PurchaseDate).ThenByDescending(p => p.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            p => new PurchaseSummaryResponse(
                p.Id,
                p.InvoiceNumber,
                p.GrnNumber,
                p.SupplierId,
                p.Supplier.Name,
                p.SupplierInvoiceNumber,
                p.PurchaseDate,
                p.SubTotal,
                p.DiscountAmount,
                p.TaxAmount,
                p.GrandTotal,
                p.PaidAmount,
                p.Status.ToString(),
                p.CreatedAt,
                p.ReceivedAt),
            cancellationToken);
    }

    public async Task<PurchaseDetailResponse> GetPurchaseByIdAsync(int id, CancellationToken cancellationToken)
    {
        var purchase = await dbContext.Purchases
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new
            {
                p.Id,
                p.InvoiceNumber,
                p.GrnNumber,
                p.SupplierId,
                SupplierName = p.Supplier.Name,
                p.SupplierInvoiceNumber,
                p.PurchaseDate,
                p.SubTotal,
                p.DiscountAmount,
                p.TaxAmount,
                p.GrandTotal,
                p.PaidAmount,
                p.Status,
                p.Notes,
                p.CreatedBy,
                p.CreatedAt,
                p.ReceivedAt,
                p.ReceivedBy,
                p.CancelledAt,
                p.CancellationReason,
                Items = p.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new
                    {
                        i.Id,
                        i.MedicineId,
                        MedicineName = i.Medicine.Name,
                        i.Medicine.Sku,
                        i.BatchNumber,
                        i.Quantity,
                        i.FreeQuantity,
                        i.UnitCost,
                        i.SellingPrice,
                        i.ManufacturingDate,
                        i.ExpiryDate,
                        BatchId = i.Batch != null ? (int?)i.Batch.Id : null
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Purchase with ID {id} was not found.");

        var itemDtos = purchase.Items
            .Select(i => new PurchaseItemResponse(
                i.Id,
                i.MedicineId,
                i.MedicineName,
                i.Sku,
                i.BatchNumber,
                i.Quantity,
                i.FreeQuantity,
                i.Quantity + i.FreeQuantity,
                i.UnitCost,
                CalculateEffectiveUnitCost(i.Quantity, i.FreeQuantity, i.UnitCost),
                i.SellingPrice,
                Math.Round(i.Quantity * i.UnitCost, 2, MidpointRounding.AwayFromZero),
                i.ManufacturingDate,
                i.ExpiryDate,
                i.BatchId))
            .ToList();

        return new PurchaseDetailResponse(
            purchase.Id,
            purchase.InvoiceNumber,
            purchase.GrnNumber,
            purchase.SupplierId,
            purchase.SupplierName,
            purchase.SupplierInvoiceNumber,
            purchase.PurchaseDate,
            purchase.SubTotal,
            purchase.DiscountAmount,
            purchase.TaxAmount,
            purchase.GrandTotal,
            purchase.PaidAmount,
            purchase.Status.ToString(),
            purchase.Notes,
            purchase.CreatedBy,
            purchase.CreatedAt,
            purchase.ReceivedAt,
            purchase.ReceivedBy,
            purchase.CancelledAt,
            purchase.CancellationReason,
            itemDtos);
    }

    public async Task<IReadOnlyList<PurchaseItemResponse>> GetPurchaseItemsAsync(int id, CancellationToken cancellationToken)
    {
        var details = await GetPurchaseByIdAsync(id, cancellationToken);
        return details.Items;
    }

    public async Task<ReceivePurchaseResponse> ReceivePurchaseAsync(
        int id,
        ReceivePurchaseRequest? request,
        string userId,
        CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var receivedAt = request?.ReceivedAt ?? utcNow;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        var purchaseHeader = await dbContext.Purchases
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new { p.Id, p.InvoiceNumber, p.Status })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Purchase with ID {id} was not found.");

        if (purchaseHeader.Status != PurchaseStatus.Draft)
        {
            throw new ConflictException(
                $"Purchase {purchaseHeader.InvoiceNumber} is in '{purchaseHeader.Status}' state and cannot be received.");
        }

        var grnNumber = $"GRN-{receivedAt:yyyy}-{id:D4}";

        // Atomic status gate prevents double-receive race conditions from creating duplicate batches.
        var updatedRows = await dbContext.Purchases
            .Where(p => p.Id == id && p.Status == PurchaseStatus.Draft)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.Status, PurchaseStatus.Received)
                .SetProperty(p => p.GrnNumber, grnNumber)
                .SetProperty(p => p.ReceivedAt, receivedAt)
                .SetProperty(p => p.ReceivedBy, userId),
                cancellationToken);

        if (updatedRows == 0)
        {
            throw new ConflictException($"Purchase {purchaseHeader.InvoiceNumber} was already processed concurrently.");
        }

        var items = await dbContext.PurchaseItems
            .AsNoTracking()
            .Where(i => i.PurchaseId == id)
            .Select(i => new
            {
                i.Id,
                i.MedicineId,
                MedicineActive = i.Medicine.IsActive,
                MedicineName = i.Medicine.Name,
                i.BatchNumber,
                i.Quantity,
                i.FreeQuantity,
                i.UnitCost,
                i.SellingPrice,
                i.ManufacturingDate,
                i.ExpiryDate
            })
            .OrderBy(i => i.Id)
            .ToListAsync(cancellationToken);

        var createdBatches = new List<(Batch Batch, int TotalQuantity)>(items.Count);

        foreach (var item in items)
        {
            if (!item.MedicineActive)
            {
                throw new UnprocessableEntityException(
                    $"Inactive medicine '{item.MedicineName}' (ID {item.MedicineId}) cannot receive new purchase stock.");
            }

            var totalQty = item.Quantity + item.FreeQuantity;
            var effectiveCost = CalculateEffectiveUnitCost(item.Quantity, item.FreeQuantity, item.UnitCost);

            var batch = new Batch
            {
                MedicineId = item.MedicineId,
                PurchaseItemId = item.Id,
                BatchNumber = item.BatchNumber,
                ManufacturingDate = item.ManufacturingDate,
                ExpiryDate = item.ExpiryDate,
                PurchasePrice = effectiveCost,
                SellingPrice = item.SellingPrice,
                InitialQuantity = totalQty,
                AvailableQuantity = totalQty,
                CreatedAt = utcNow
            };

            dbContext.Batches.Add(batch);
            createdBatches.Add((batch, totalQty));
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var totalReceivedQuantity = 0;
        foreach (var (batch, totalQty) in createdBatches)
        {
            totalReceivedQuantity += totalQty;
            dbContext.StockTransactions.Add(new StockTransaction
            {
                MedicineId = batch.MedicineId,
                BatchId = batch.Id,
                TransactionType = StockTransactionType.PurchaseIn,
                QuantityIn = totalQty,
                QuantityOut = 0,
                BalanceAfter = totalQty,
                ReferenceType = "Purchase",
                ReferenceId = id,
                Reason = $"Received via {grnNumber}",
                CreatedAt = utcNow,
                CreatedBy = userId
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.LogAsync(
            userId,
            "PurchaseReceived",
            "Purchase",
            id.ToString(),
            $"Received purchase {purchaseHeader.InvoiceNumber} ({grnNumber}); total units={totalReceivedQuantity}.",
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new ReceivePurchaseResponse(
            id,
            purchaseHeader.InvoiceNumber,
            grnNumber,
            PurchaseStatus.Received.ToString(),
            totalReceivedQuantity,
            receivedAt,
            "Purchase received successfully.");
    }

    public async Task<PurchaseSummaryResponse> CancelPurchaseAsync(
        int id,
        CancelPurchaseRequest? request,
        string userId,
        CancellationToken cancellationToken)
    {
        var purchase = await dbContext.Purchases
            .Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Purchase with ID {id} was not found.");

        if (purchase.Status != PurchaseStatus.Draft)
        {
            throw new ConflictException(
                $"Purchase {purchase.InvoiceNumber} is in '{purchase.Status}' state and cannot be cancelled.");
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var reason = string.IsNullOrWhiteSpace(request?.Reason) ? null : request.Reason.Trim();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        purchase.Status = PurchaseStatus.Cancelled;
        purchase.CancelledAt = utcNow;
        purchase.CancelledBy = userId;
        purchase.CancellationReason = reason;

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.LogAsync(
            userId,
            "PurchaseCancelled",
            "Purchase",
            purchase.Id.ToString(),
            $"Cancelled draft purchase {purchase.InvoiceNumber}. Reason: {reason ?? "N/A"}",
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new PurchaseSummaryResponse(
            purchase.Id,
            purchase.InvoiceNumber,
            purchase.GrnNumber,
            purchase.SupplierId,
            purchase.Supplier.Name,
            purchase.SupplierInvoiceNumber,
            purchase.PurchaseDate,
            purchase.SubTotal,
            purchase.DiscountAmount,
            purchase.TaxAmount,
            purchase.GrandTotal,
            purchase.PaidAmount,
            purchase.Status.ToString(),
            purchase.CreatedAt,
            purchase.ReceivedAt);
    }

    public async Task<PurchaseDetailResponse> RecordPaymentAsync(
        int id,
        RecordPurchasePaymentRequest request,
        string userId,
        CancellationToken cancellationToken)
    {
        var amount = Math.Round(request.Amount, 2, MidpointRounding.AwayFromZero);
        if (amount <= 0)
        {
            throw new BadRequestException("Payment amount must be greater than zero.");
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        var purchase = await dbContext.Purchases
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Purchase with ID {id} was not found.");

        if (purchase.Status == PurchaseStatus.Cancelled)
        {
            throw new ConflictException($"Cannot record payment for cancelled purchase {purchase.InvoiceNumber}.");
        }

        if (purchase.PaidAmount + amount > purchase.GrandTotal)
        {
            throw new UnprocessableEntityException(
                $"Payment of {amount:F2} exceeds remaining payable balance ({purchase.GrandTotal - purchase.PaidAmount:F2}).");
        }

        purchase.PaidAmount += amount;

        dbContext.Payments.Add(new Payment
        {
            PurchaseId = purchase.Id,
            Direction = PaymentDirection.SupplierPayment,
            Method = request.Method,
            Amount = amount,
            ReferenceNumber = string.IsNullOrWhiteSpace(request.ReferenceNumber) ? null : request.ReferenceNumber.Trim(),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            PaidAt = utcNow,
            CreatedBy = userId
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.LogAsync(
            userId,
            "PurchasePaymentRecorded",
            "Purchase",
            purchase.Id.ToString(),
            $"Recorded supplier payment {amount:F2} via {request.Method} on {purchase.InvoiceNumber}.",
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return await GetPurchaseByIdAsync(purchase.Id, cancellationToken);
    }
}
