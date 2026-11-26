using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PharmacyManagement.API.Configuration;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Sales;
using PharmacyManagement.API.Enums;
using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Models;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Services.Implementations;

public sealed class SaleService(
    ApplicationDbContext dbContext,
    IAuditLogService auditLogService,
    IOptions<PharmacyOptions> pharmacyOptions,
    TimeProvider timeProvider) : ISaleService
{
    private readonly PharmacyOptions _pharmacyOptions = pharmacyOptions.Value;

    public async Task<CreateSaleOutcome> CreateSaleAsync(
        CreateSaleRequest request,
        string? headerIdempotencyKey,
        string userId,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            throw new BadRequestException("At least one sale item is required.");
        }

        if (request.Items.GroupBy(i => i.MedicineId).Any(g => g.Count() > 1))
        {
            throw new BadRequestException("Duplicate medicine IDs in a single sale request are not supported; combine quantities into one line.");
        }

        var idempotencyKey = NormalizeOptional(headerIdempotencyKey) ?? NormalizeOptional(request.IdempotencyKey);
        if (idempotencyKey is not null)
        {
            var existingId = await dbContext.Sales
                .AsNoTracking()
                .Where(s => s.CreatedBy == userId && s.IdempotencyKey == idempotencyKey)
                .Select(s => (int?)s.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (existingId.HasValue)
            {
                var replay = await GetSaleByIdAsync(existingId.Value, null, cancellationToken);
                return new CreateSaleOutcome(replay, true);
            }
        }

        if (request.CustomerId.HasValue)
        {
            var customerExists = await dbContext.Customers
                .AsNoTracking()
                .AnyAsync(c => c.Id == request.CustomerId.Value && c.IsActive, cancellationToken);

            if (!customerExists)
            {
                throw new BadRequestException($"Active Customer with ID {request.CustomerId.Value} was not found.");
            }
        }

        var paymentsInput = request.Payments ?? [];
        foreach (var payment in paymentsInput)
        {
            if (payment.Amount <= 0)
            {
                throw new BadRequestException("Payment amount must be greater than zero.");
            }
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);
        var expiryCutoff = _pharmacyOptions.AllowSaleOnExpiryDate ? businessDate.AddDays(-1) : businessDate;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        try
        {
            var requestedMedicineIds = request.Items
                .Select(i => i.MedicineId)
                .Distinct()
                .OrderBy(id => id)
                .ToList();

            var medicines = await dbContext.Medicines
                .AsNoTracking()
                .Where(m => requestedMedicineIds.Contains(m.Id))
                .Select(m => new { m.Id, m.Name, m.IsActive })
                .ToDictionaryAsync(m => m.Id, cancellationToken);

            foreach (var medId in requestedMedicineIds)
            {
                if (!medicines.TryGetValue(medId, out var med))
                {
                    throw new BadRequestException($"Medicine with ID {medId} was not found.");
                }

                if (!med.IsActive)
                {
                    throw new UnprocessableEntityException($"Inactive medicine '{med.Name}' (ID {med.Id}) cannot be sold.");
                }
            }

            var itemByMedicine = request.Items.ToDictionary(i => i.MedicineId);
            var allocatedLines = new List<(CreateSaleItemRequest Request, string MedicineName, IReadOnlyList<FefoAllocationResult> Allocations)>(requestedMedicineIds.Count);

            // Deterministic MedicineId ordering prevents multi-item lock-order deadlocks across concurrent cashiers.
            foreach (var medId in requestedMedicineIds)
            {
                var medName = medicines[medId].Name;
                var lineReq = itemByMedicine[medId];

                var candidateBatches = await QueryCandidateBatchesForUpdateAsync(medId, cancellationToken);
                var allocations = FefoBatchAllocator.Allocate(
                    medName,
                    lineReq.Quantity,
                    candidateBatches,
                    businessDate,
                    _pharmacyOptions.AllowSaleOnExpiryDate);

                allocatedLines.Add((lineReq, medName, allocations));
            }

            decimal subTotal = 0m;
            var saleItems = new List<SaleItem>(allocatedLines.Count);
            var stockMovements = new List<(int MedicineId, int BatchId, int QuantityOut, int BalanceAfter)>();

            foreach (var (lineReq, _, allocations) in allocatedLines)
            {
                decimal lineGross = 0m;
                decimal lineCostTotal = 0m;
                var batchAllocEntities = new List<SaleItemBatchAllocation>(allocations.Count);

                foreach (var alloc in allocations)
                {
                    var updatedRows = await dbContext.Batches
                        .Where(b => b.Id == alloc.BatchId
                                    && b.AvailableQuantity >= alloc.Quantity
                                    && b.ExpiryDate > expiryCutoff)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(b => b.AvailableQuantity, b => b.AvailableQuantity - alloc.Quantity),
                            cancellationToken);

                    if (updatedRows != 1)
                    {
                        throw new ConflictException(
                            $"Insufficient stock or concurrent modification on batch '{alloc.BatchNumber}'.");
                    }

                    var balanceAfter = await dbContext.Batches
                        .AsNoTracking()
                        .Where(b => b.Id == alloc.BatchId)
                        .Select(b => b.AvailableQuantity)
                        .FirstAsync(cancellationToken);

                    lineGross += Math.Round(alloc.Quantity * alloc.UnitPrice, 2, MidpointRounding.AwayFromZero);
                    lineCostTotal += alloc.Quantity * alloc.UnitCost;

                    batchAllocEntities.Add(new SaleItemBatchAllocation
                    {
                        BatchId = alloc.BatchId,
                        Quantity = alloc.Quantity,
                        ReturnedQuantity = 0,
                        UnitPrice = alloc.UnitPrice,
                        UnitCost = alloc.UnitCost
                    });

                    stockMovements.Add((lineReq.MedicineId, alloc.BatchId, alloc.Quantity, balanceAfter));
                }

                var distinctPrices = allocations.Select(a => a.UnitPrice).Distinct().Count();
                var displayUnitPrice = distinctPrices == 1
                    ? allocations[0].UnitPrice
                    : Math.Round(lineGross / lineReq.Quantity, 2, MidpointRounding.AwayFromZero);

                var weightedUnitCost = Math.Round(lineCostTotal / lineReq.Quantity, 4, MidpointRounding.AwayFromZero);

                subTotal += lineGross;

                saleItems.Add(new SaleItem
                {
                    MedicineId = lineReq.MedicineId,
                    Quantity = lineReq.Quantity,
                    ReturnedQuantity = 0,
                    UnitPrice = displayUnitPrice,
                    UnitCost = weightedUnitCost,
                    DiscountAmount = 0m,
                    LineTotal = lineGross,
                    BatchAllocations = batchAllocEntities
                });
            }

            var discount = Math.Round(request.DiscountAmount, 2, MidpointRounding.AwayFromZero);
            if (discount < 0m || discount > subTotal)
            {
                throw new BadRequestException($"Discount amount ({discount:F2}) cannot be negative or exceed subtotal ({subTotal:F2}).");
            }

            var maxAllowedDiscount = Math.Round(
                subTotal * (_pharmacyOptions.MaxDiscountPercent / 100m),
                2,
                MidpointRounding.AwayFromZero);

            if (discount > maxAllowedDiscount)
            {
                throw new UnprocessableEntityException(
                    $"Discount {discount:F2} exceeds the maximum allowed policy discount ({_pharmacyOptions.MaxDiscountPercent}% = {maxAllowedDiscount:F2}).");
            }

            var taxableAmount = subTotal - discount;
            var taxRate = _pharmacyOptions.DefaultTaxRatePercent;
            var taxAmount = Math.Round(taxableAmount * (taxRate / 100m), 2, MidpointRounding.AwayFromZero);
            var grandTotal = taxableAmount + taxAmount;

            var paidAmount = paymentsInput.Sum(p => Math.Round(p.Amount, 2, MidpointRounding.AwayFromZero));
            if (paidAmount > grandTotal)
            {
                throw new UnprocessableEntityException(
                    $"Total payment ({paidAmount:F2}) cannot exceed GrandTotal ({grandTotal:F2}).");
            }

            var dueAmount = grandTotal - paidAmount;
            var paymentStatus = ResolvePaymentStatus(grandTotal, paidAmount);

            var paymentEntities = paymentsInput.Select(p => new Payment
            {
                Direction = PaymentDirection.Receipt,
                Method = p.Method,
                Amount = Math.Round(p.Amount, 2, MidpointRounding.AwayFromZero),
                ReferenceNumber = NormalizeOptional(p.ReferenceNumber),
                Notes = NormalizeOptional(p.Notes),
                PaidAt = utcNow,
                CreatedBy = userId
            }).ToList();

            var sale = new Sale
            {
                InvoiceNumber = $"TMP-{Guid.NewGuid():N}"[..24],
                CustomerId = request.CustomerId,
                SaleDate = utcNow,
                SubTotal = subTotal,
                DiscountAmount = discount,
                TaxRatePercent = taxRate,
                TaxAmount = taxAmount,
                GrandTotal = grandTotal,
                PaidAmount = paidAmount,
                DueAmount = dueAmount,
                Status = SaleStatus.Completed,
                PaymentStatus = paymentStatus,
                IdempotencyKey = idempotencyKey,
                Notes = NormalizeOptional(request.Notes),
                CreatedBy = userId,
                CreatedAt = utcNow,
                Items = saleItems,
                Payments = paymentEntities
            };

            dbContext.Sales.Add(sale);
            await dbContext.SaveChangesAsync(cancellationToken);

            sale.InvoiceNumber = $"SAL-{utcNow:yyyy}-{sale.Id:D4}";

            foreach (var movement in stockMovements)
            {
                dbContext.StockTransactions.Add(new StockTransaction
                {
                    MedicineId = movement.MedicineId,
                    BatchId = movement.BatchId,
                    TransactionType = StockTransactionType.SaleOut,
                    QuantityIn = 0,
                    QuantityOut = movement.QuantityOut,
                    BalanceAfter = movement.BalanceAfter,
                    ReferenceType = "Sale",
                    ReferenceId = sale.Id,
                    Reason = $"Sold via {sale.InvoiceNumber}",
                    CreatedAt = utcNow,
                    CreatedBy = userId
                });
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            await auditLogService.LogAsync(
                userId,
                "SaleCompleted",
                "Sale",
                sale.Id.ToString(),
                $"Completed sale {sale.InvoiceNumber}; GrandTotal={grandTotal:F2}, Paid={paidAmount:F2}, Due={dueAmount:F2}.",
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            var created = await GetSaleByIdAsync(sale.Id, null, cancellationToken);
            return new CreateSaleOutcome(created, false);
        }
        catch (DbUpdateException ex) when (idempotencyKey is not null && DbExceptionClassifier.IsUniqueViolation(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            dbContext.ChangeTracker.Clear();

            var existingId = await dbContext.Sales
                .AsNoTracking()
                .Where(s => s.CreatedBy == userId && s.IdempotencyKey == idempotencyKey)
                .Select(s => (int?)s.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (existingId.HasValue)
            {
                var replay = await GetSaleByIdAsync(existingId.Value, null, cancellationToken);
                return new CreateSaleOutcome(replay, true);
            }

            throw;
        }
    }

    public async Task<PagedResponse<SaleSummaryResponse>> GetSalesAsync(
        SaleQueryParameters queryParameters,
        string? restrictToUserId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Sales.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(restrictToUserId))
        {
            query = query.Where(s => s.CreatedBy == restrictToUserId);
        }

        if (queryParameters.CustomerId.HasValue)
        {
            query = query.Where(s => s.CustomerId == queryParameters.CustomerId.Value);
        }

        if (queryParameters.Status.HasValue)
        {
            query = query.Where(s => s.Status == queryParameters.Status.Value);
        }

        if (queryParameters.PaymentStatus.HasValue)
        {
            query = query.Where(s => s.PaymentStatus == queryParameters.PaymentStatus.Value);
        }

        if (queryParameters.FromDate.HasValue)
        {
            query = query.Where(s => s.SaleDate >= queryParameters.FromDate.Value);
        }

        if (queryParameters.ToDate.HasValue)
        {
            query = query.Where(s => s.SaleDate <= queryParameters.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(s =>
                s.InvoiceNumber.ToLower().Contains(term) ||
                (s.Customer != null && s.Customer.Name.ToLower().Contains(term)));
        }

        query = query.OrderByDescending(s => s.SaleDate).ThenByDescending(s => s.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            s => new SaleSummaryResponse(
                s.Id,
                s.InvoiceNumber,
                s.CustomerId,
                s.Customer != null ? s.Customer.Name : null,
                s.SaleDate,
                s.SubTotal,
                s.DiscountAmount,
                s.TaxAmount,
                s.GrandTotal,
                s.PaidAmount,
                s.DueAmount,
                s.Status.ToString(),
                s.PaymentStatus.ToString(),
                s.CreatedBy),
            cancellationToken);
    }

    public async Task<SaleResponse> GetSaleByIdAsync(
        int id,
        string? restrictToUserId,
        CancellationToken cancellationToken)
    {
        var sale = await dbContext.Sales
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new
            {
                s.Id,
                s.InvoiceNumber,
                s.CustomerId,
                CustomerName = s.Customer != null ? s.Customer.Name : null,
                s.SaleDate,
                s.SubTotal,
                s.DiscountAmount,
                s.TaxRatePercent,
                s.TaxAmount,
                s.GrandTotal,
                s.PaidAmount,
                s.DueAmount,
                s.Status,
                s.PaymentStatus,
                s.IdempotencyKey,
                s.Notes,
                s.CreatedBy,
                s.CreatedAt,
                Items = s.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new SaleItemDto(
                        i.Id,
                        i.MedicineId,
                        i.Medicine.Name,
                        i.Medicine.Sku,
                        i.Quantity,
                        i.ReturnedQuantity,
                        i.UnitPrice,
                        i.UnitCost,
                        i.DiscountAmount,
                        i.LineTotal))
                    .ToList(),
                Payments = s.Payments
                    .OrderBy(p => p.PaidAt)
                    .ThenBy(p => p.Id)
                    .Select(p => new SalePaymentDto(
                        p.Id,
                        p.Direction.ToString(),
                        p.Method.ToString(),
                        p.Amount,
                        p.ReferenceNumber,
                        p.PaidAt))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Sale with ID {id} was not found.");

        EnforceCashierScope(sale.CreatedBy, restrictToUserId);

        return new SaleResponse(
            sale.Id,
            sale.InvoiceNumber,
            sale.CustomerId,
            sale.CustomerName,
            sale.SaleDate,
            sale.SubTotal,
            sale.DiscountAmount,
            sale.TaxRatePercent,
            sale.TaxAmount,
            sale.GrandTotal,
            sale.PaidAmount,
            sale.DueAmount,
            sale.Status.ToString(),
            sale.PaymentStatus.ToString(),
            sale.IdempotencyKey,
            sale.Notes,
            sale.CreatedBy,
            sale.CreatedAt,
            sale.Items,
            sale.Payments);
    }

    public async Task<SaleInvoiceResponse> GetSaleInvoiceAsync(
        int id,
        string? restrictToUserId,
        CancellationToken cancellationToken)
    {
        var invoice = await dbContext.Sales
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new
            {
                s.Id,
                s.InvoiceNumber,
                s.SaleDate,
                s.CreatedBy,
                CashierName = s.CreatedByUser.FullName,
                CustomerName = s.Customer != null ? s.Customer.Name : null,
                CustomerPhone = s.Customer != null ? s.Customer.Phone : null,
                s.SubTotal,
                s.DiscountAmount,
                s.TaxRatePercent,
                s.TaxAmount,
                s.GrandTotal,
                s.PaidAmount,
                s.DueAmount,
                s.Status,
                s.PaymentStatus,
                Items = s.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new SaleItemDto(
                        i.Id,
                        i.MedicineId,
                        i.Medicine.Name,
                        i.Medicine.Sku,
                        i.Quantity,
                        i.ReturnedQuantity,
                        i.UnitPrice,
                        i.UnitCost,
                        i.DiscountAmount,
                        i.LineTotal))
                    .ToList(),
                Payments = s.Payments
                    .OrderBy(p => p.PaidAt)
                    .ThenBy(p => p.Id)
                    .Select(p => new SalePaymentDto(
                        p.Id,
                        p.Direction.ToString(),
                        p.Method.ToString(),
                        p.Amount,
                        p.ReferenceNumber,
                        p.PaidAt))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Sale with ID {id} was not found.");

        EnforceCashierScope(invoice.CreatedBy, restrictToUserId);

        return new SaleInvoiceResponse(
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.SaleDate,
            invoice.CreatedBy,
            invoice.CashierName,
            invoice.CustomerName,
            invoice.CustomerPhone,
            invoice.SubTotal,
            invoice.DiscountAmount,
            invoice.TaxRatePercent,
            invoice.TaxAmount,
            invoice.GrandTotal,
            invoice.PaidAmount,
            invoice.DueAmount,
            invoice.Status.ToString(),
            invoice.PaymentStatus.ToString(),
            invoice.Items,
            invoice.Payments);
    }

    public async Task<IReadOnlyList<SaleAllocationDto>> GetSaleAllocationsAsync(
        int id,
        string? restrictToUserId,
        CancellationToken cancellationToken)
    {
        var header = await dbContext.Sales
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new { s.Id, s.CreatedBy })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Sale with ID {id} was not found.");

        EnforceCashierScope(header.CreatedBy, restrictToUserId);

        return await dbContext.SaleItemBatchAllocations
            .AsNoTracking()
            .Where(a => a.SaleItem.SaleId == id)
            .OrderBy(a => a.SaleItemId)
            .ThenBy(a => a.Id)
            .Select(a => new SaleAllocationDto(
                a.Id,
                a.SaleItemId,
                a.SaleItem.MedicineId,
                a.SaleItem.Medicine.Name,
                a.BatchId,
                a.Batch.BatchNumber,
                a.Batch.ExpiryDate,
                a.Quantity,
                a.ReturnedQuantity,
                a.UnitPrice,
                a.UnitCost))
            .ToListAsync(cancellationToken);
    }

    public async Task<SaleResponse> RecordPaymentAsync(
        int id,
        RecordSalePaymentRequest request,
        string userId,
        string? restrictToUserId,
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

        var sale = await dbContext.Sales
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Sale with ID {id} was not found.");

        EnforceCashierScope(sale.CreatedBy, restrictToUserId);

        if (sale.Status is SaleStatus.Cancelled or SaleStatus.Returned)
        {
            throw new ConflictException($"Cannot record payment on a '{sale.Status}' sale.");
        }

        if (amount > sale.DueAmount)
        {
            throw new UnprocessableEntityException(
                $"Payment amount ({amount:F2}) exceeds outstanding DueAmount ({sale.DueAmount:F2}).");
        }

        sale.PaidAmount += amount;
        sale.DueAmount -= amount;
        sale.PaymentStatus = sale.DueAmount == 0m ? PaymentStatus.Paid : PaymentStatus.PartiallyPaid;

        dbContext.Payments.Add(new Payment
        {
            SaleId = sale.Id,
            Direction = PaymentDirection.Receipt,
            Method = request.Method,
            Amount = amount,
            ReferenceNumber = NormalizeOptional(request.ReferenceNumber),
            Notes = NormalizeOptional(request.Notes),
            PaidAt = utcNow,
            CreatedBy = userId
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.LogAsync(
            userId,
            "SalePaymentRecorded",
            "Sale",
            sale.Id.ToString(),
            $"Recorded {amount:F2} via {request.Method} on {sale.InvoiceNumber}; RemainingDue={sale.DueAmount:F2}.",
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return await GetSaleByIdAsync(sale.Id, null, cancellationToken);
    }

    public async Task<SaleReturnResponse> CreateReturnAsync(
        int id,
        CreateSaleReturnRequest request,
        string userId,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            throw new BadRequestException("At least one return item is required.");
        }

        if (request.Items.GroupBy(i => i.MedicineId).Any(g => g.Count() > 1))
        {
            throw new BadRequestException("Duplicate medicine IDs in a single return request are not supported.");
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var reason = request.Reason.Trim();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        var sale = await dbContext.Sales
            .Include(s => s.Items)
                .ThenInclude(si => si.Medicine)
            .Include(s => s.Items)
                .ThenInclude(si => si.BatchAllocations)
                    .ThenInclude(a => a.Batch)
            .Include(s => s.Returns)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Sale with ID {id} was not found.");

        if (sale.Status is SaleStatus.Cancelled or SaleStatus.Returned)
        {
            throw new ConflictException($"Sale {sale.InvoiceNumber} is in '{sale.Status}' state and cannot be returned.");
        }

        var saleItemsByMed = sale.Items.ToDictionary(i => i.MedicineId);
        var priorRefundedTotal = sale.Returns.Sum(r => r.TotalRefundAmount);
        var netRatio = sale.SubTotal > 0m ? sale.GrandTotal / sale.SubTotal : 1m;

        var returnItems = new List<SaleReturnItem>();
        var batchRestores = new List<(int MedicineId, int BatchId, int QuantityIn, string BatchNumber)>();

        foreach (var reqItem in request.Items)
        {
            if (!saleItemsByMed.TryGetValue(reqItem.MedicineId, out var saleItem))
            {
                throw new BadRequestException($"Medicine ID {reqItem.MedicineId} does not belong to sale {sale.InvoiceNumber}.");
            }

            var returnable = saleItem.Quantity - saleItem.ReturnedQuantity;
            if (reqItem.Quantity > returnable)
            {
                throw new UnprocessableEntityException(
                    $"Cannot return {reqItem.Quantity} units of '{saleItem.Medicine.Name}'. Remaining returnable quantity: {returnable}.");
            }

            var remainingToReturn = reqItem.Quantity;
            var allocationsOrdered = saleItem.BatchAllocations
                .Where(a => a.Quantity - a.ReturnedQuantity > 0)
                .OrderByDescending(a => a.Id)
                .ToList();

            foreach (var alloc in allocationsOrdered)
            {
                if (remainingToReturn == 0)
                {
                    break;
                }

                var allocReturnable = alloc.Quantity - alloc.ReturnedQuantity;
                var restoreQty = Math.Min(remainingToReturn, allocReturnable);

                // Detach tracked Batch navigation before atomic ExecuteUpdateAsync to keep ChangeTracker clean.
                var batchNumber = alloc.Batch.BatchNumber;
                dbContext.Entry(alloc.Batch).State = EntityState.Detached;

                await dbContext.Batches
                    .Where(b => b.Id == alloc.BatchId)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(b => b.AvailableQuantity, b => b.AvailableQuantity + restoreQty),
                        cancellationToken);

                alloc.ReturnedQuantity += restoreQty;
                saleItem.ReturnedQuantity += restoreQty;
                remainingToReturn -= restoreQty;

                var itemRefund = Math.Round(restoreQty * alloc.UnitPrice * netRatio, 2, MidpointRounding.AwayFromZero);

                returnItems.Add(new SaleReturnItem
                {
                    SaleItemId = saleItem.Id,
                    BatchId = alloc.BatchId,
                    Quantity = restoreQty,
                    UnitPrice = alloc.UnitPrice,
                    UnitCost = alloc.UnitCost,
                    RefundAmount = itemRefund
                });

                batchRestores.Add((saleItem.MedicineId, alloc.BatchId, restoreQty, batchNumber));
            }
        }

        var isFullReturn = sale.Items.All(i => i.ReturnedQuantity == i.Quantity);
        var totalRefundAmount = returnItems.Sum(ri => ri.RefundAmount);

        if (isFullReturn)
        {
            var exactRemainingSaleValue = sale.GrandTotal - priorRefundedTotal;
            var delta = exactRemainingSaleValue - totalRefundAmount;
            if (delta != 0m && returnItems.Count > 0)
            {
                returnItems[^1].RefundAmount += delta;
                totalRefundAmount = exactRemainingSaleValue;
            }
        }
        else if (totalRefundAmount > sale.GrandTotal - priorRefundedTotal)
        {
            totalRefundAmount = sale.GrandTotal - priorRefundedTotal;
        }

        var saleReturn = new SaleReturn
        {
            ReturnNumber = $"TMP-{Guid.NewGuid():N}"[..24],
            SaleId = sale.Id,
            ReturnDate = utcNow,
            Reason = reason,
            TotalRefundAmount = totalRefundAmount,
            CreatedBy = userId,
            CreatedAt = utcNow,
            Items = returnItems
        };

        dbContext.SaleReturns.Add(saleReturn);

        sale.Status = isFullReturn ? SaleStatus.Returned : SaleStatus.PartiallyReturned;

        var dueReduction = Math.Min(sale.DueAmount, totalRefundAmount);
        sale.DueAmount -= dueReduction;
        var cashRefund = totalRefundAmount - dueReduction;

        if (cashRefund > 0m)
        {
            sale.PaidAmount = Math.Max(0m, sale.PaidAmount - cashRefund);
            dbContext.Payments.Add(new Payment
            {
                SaleId = sale.Id,
                Direction = PaymentDirection.Refund,
                Method = request.RefundMethod ?? PaymentMethod.Cash,
                Amount = cashRefund,
                Notes = $"Refund for return on {sale.InvoiceNumber}: {reason}",
                PaidAt = utcNow,
                CreatedBy = userId
            });
        }

        if (isFullReturn && sale.DueAmount == 0m)
        {
            sale.PaymentStatus = PaymentStatus.Refunded;
        }
        else if (sale.DueAmount == 0m)
        {
            sale.PaymentStatus = PaymentStatus.Paid;
        }
        else if (sale.PaidAmount > 0m)
        {
            sale.PaymentStatus = PaymentStatus.PartiallyPaid;
        }
        else
        {
            sale.PaymentStatus = PaymentStatus.Unpaid;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        saleReturn.ReturnNumber = $"RET-{utcNow:yyyy}-{saleReturn.Id:D4}";

        foreach (var restore in batchRestores)
        {
            var balanceAfter = await dbContext.Batches
                .AsNoTracking()
                .Where(b => b.Id == restore.BatchId)
                .Select(b => b.AvailableQuantity)
                .FirstAsync(cancellationToken);

            dbContext.StockTransactions.Add(new StockTransaction
            {
                MedicineId = restore.MedicineId,
                BatchId = restore.BatchId,
                TransactionType = StockTransactionType.SaleReturnIn,
                QuantityIn = restore.QuantityIn,
                QuantityOut = 0,
                BalanceAfter = balanceAfter,
                ReferenceType = "SaleReturn",
                ReferenceId = saleReturn.Id,
                Reason = $"Return {saleReturn.ReturnNumber}: {reason}",
                CreatedAt = utcNow,
                CreatedBy = userId
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.LogAsync(
            userId,
            "SaleReturned",
            "SaleReturn",
            saleReturn.Id.ToString(),
            $"Processed return {saleReturn.ReturnNumber} for sale {sale.InvoiceNumber}; Refund={totalRefundAmount:F2}, CashRefund={cashRefund:F2}.",
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        var medNamesById = sale.Items.ToDictionary(i => i.MedicineId, i => i.Medicine.Name);
        var saleItemMedById = sale.Items.ToDictionary(i => i.Id, i => i.MedicineId);
        var batchNumbersById = batchRestores.DistinctBy(x => x.BatchId).ToDictionary(x => x.BatchId, x => x.BatchNumber);

        return new SaleReturnResponse(
            saleReturn.Id,
            saleReturn.ReturnNumber,
            sale.Id,
            sale.InvoiceNumber,
            saleReturn.ReturnDate,
            saleReturn.Reason,
            saleReturn.TotalRefundAmount,
            sale.Status.ToString(),
            sale.PaymentStatus.ToString(),
            saleReturn.Items.Select(ri =>
            {
                var medId = saleItemMedById[ri.SaleItemId];
                return new SaleReturnItemDto(
                    ri.Id,
                    ri.SaleItemId,
                    medId,
                    medNamesById[medId],
                    ri.BatchId,
                    batchNumbersById[ri.BatchId],
                    ri.Quantity,
                    ri.UnitPrice,
                    ri.UnitCost,
                    ri.RefundAmount);
            }).ToList());
    }

    private async Task<List<FefoCandidateBatch>> QueryCandidateBatchesForUpdateAsync(
        int medicineId,
        CancellationToken cancellationToken)
    {
        if (dbContext.Database.IsSqlServer())
        {
            // ARCHITECTURAL INTENT: Acquire deterministic UPDLOCK/ROWLOCK on candidate batches inside
            // the ReadCommitted transaction so concurrent cashiers serialize cleanly without overselling.
            return await dbContext.Batches
                .FromSqlInterpolated($@"
                    SELECT * FROM Batches WITH (UPDLOCK, ROWLOCK)
                    WHERE MedicineId = {medicineId}
                      AND AvailableQuantity > 0")
                .AsNoTracking()
                .OrderBy(b => b.ExpiryDate)
                .ThenBy(b => b.Id)
                .Select(b => new FefoCandidateBatch(
                    b.Id,
                    b.BatchNumber,
                    b.ExpiryDate,
                    b.AvailableQuantity,
                    b.PurchasePrice,
                    b.SellingPrice))
                .ToListAsync(cancellationToken);
        }

        return await dbContext.Batches
            .AsNoTracking()
            .Where(b => b.MedicineId == medicineId && b.AvailableQuantity > 0)
            .OrderBy(b => b.ExpiryDate)
            .ThenBy(b => b.Id)
            .Select(b => new FefoCandidateBatch(
                b.Id,
                b.BatchNumber,
                b.ExpiryDate,
                b.AvailableQuantity,
                b.PurchasePrice,
                b.SellingPrice))
            .ToListAsync(cancellationToken);
    }

    private static PaymentStatus ResolvePaymentStatus(decimal grandTotal, decimal paidAmount)
    {
        if (grandTotal == 0m || paidAmount >= grandTotal)
        {
            return PaymentStatus.Paid;
        }

        return paidAmount > 0m ? PaymentStatus.PartiallyPaid : PaymentStatus.Unpaid;
    }

    private static void EnforceCashierScope(string ownerUserId, string? restrictToUserId)
    {
        if (!string.IsNullOrWhiteSpace(restrictToUserId)
            && !string.Equals(ownerUserId, restrictToUserId, StringComparison.Ordinal))
        {
            throw new ForbiddenException("Cashiers can only access or modify sales they created.");
        }
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
