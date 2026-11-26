using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PharmacyManagement.API.Configuration;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Inventory;
using PharmacyManagement.API.Enums;
using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Models;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Services.Implementations;

public sealed class InventoryService(
    ApplicationDbContext dbContext,
    IAuditLogService auditLogService,
    IOptions<PharmacyOptions> pharmacyOptions,
    TimeProvider timeProvider) : IInventoryService
{
    private readonly PharmacyOptions _pharmacyOptions = pharmacyOptions.Value;

    public async Task<PagedResponse<MedicineStockSummaryDto>> GetCurrentStockAsync(
        StockQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var expiryCutoff = GetExpiryCutoffDate();

        var query = dbContext.Medicines
            .AsNoTracking()
            .Where(m => m.IsActive);

        if (queryParameters.CategoryId.HasValue)
        {
            query = query.Where(m => m.CategoryId == queryParameters.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(m =>
                m.Name.ToLower().Contains(term) ||
                m.Sku.ToLower().Contains(term));
        }

        var projected = query
            .Select(m => new
            {
                m.Id,
                m.Name,
                m.Sku,
                CategoryName = m.Category.Name,
                UnitAbbr = m.Unit.Abbreviation,
                m.ReorderLevel,
                AvailableQuantity = m.Batches
                    .Where(b => b.AvailableQuantity > 0 && b.ExpiryDate > expiryCutoff)
                    .Sum(b => (int?)b.AvailableQuantity) ?? 0,
                ExpiredQuantity = m.Batches
                    .Where(b => b.AvailableQuantity > 0 && b.ExpiryDate <= expiryCutoff)
                    .Sum(b => (int?)b.AvailableQuantity) ?? 0,
                ActiveBatchCount = m.Batches
                    .Count(b => b.AvailableQuantity > 0 && b.ExpiryDate > expiryCutoff)
            });

        if (queryParameters.LowStockOnly)
        {
            projected = projected.Where(x => x.AvailableQuantity <= x.ReorderLevel);
        }

        projected = projected.OrderBy(x => x.Name).ThenBy(x => x.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            projected,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            x => new MedicineStockSummaryDto(
                x.Id,
                x.Name,
                x.Sku,
                x.CategoryName,
                x.UnitAbbr,
                x.ReorderLevel,
                x.AvailableQuantity,
                x.ExpiredQuantity,
                x.ActiveBatchCount,
                x.AvailableQuantity <= x.ReorderLevel),
            cancellationToken);
    }

    public async Task<LowStockListResponse> GetLowStockAsync(CancellationToken cancellationToken)
    {
        var expiryCutoff = GetExpiryCutoffDate();

        var items = await dbContext.Medicines
            .AsNoTracking()
            .Where(m => m.IsActive)
            .Select(m => new
            {
                m.Id,
                m.Name,
                m.Sku,
                m.ReorderLevel,
                AvailableQuantity = m.Batches
                    .Where(b => b.AvailableQuantity > 0 && b.ExpiryDate > expiryCutoff)
                    .Sum(b => (int?)b.AvailableQuantity) ?? 0
            })
            .Where(x => x.AvailableQuantity <= x.ReorderLevel)
            .OrderBy(x => x.AvailableQuantity)
            .ThenBy(x => x.Name)
            .Select(x => new LowStockItemDto(
                x.Id,
                x.Name,
                x.Sku,
                x.AvailableQuantity,
                x.ReorderLevel,
                x.AvailableQuantity == 0 ? "OutOfStock" : "LowStock"))
            .ToListAsync(cancellationToken);

        return new LowStockListResponse(items, items.Count);
    }

    public async Task<NearExpiryListResponse> GetNearExpiryAsync(int? days, CancellationToken cancellationToken)
    {
        var thresholdDays = days ?? _pharmacyOptions.NearExpiryThresholdDays;
        if (thresholdDays < 1 || thresholdDays > 730)
        {
            throw new BadRequestException("Days threshold must be between 1 and 730.");
        }

        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);
        var expiryCutoff = GetExpiryCutoffDate();
        var windowEnd = businessDate.AddDays(thresholdDays);

        var rows = await dbContext.Batches
            .AsNoTracking()
            .Where(b => b.AvailableQuantity > 0 && b.ExpiryDate > expiryCutoff && b.ExpiryDate <= windowEnd)
            .OrderBy(b => b.ExpiryDate)
            .ThenBy(b => b.Id)
            .Select(b => new
            {
                b.Id,
                b.MedicineId,
                MedicineName = b.Medicine.Name,
                b.Medicine.Sku,
                b.BatchNumber,
                b.AvailableQuantity,
                b.ExpiryDate
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(b => new NearExpiryItemDto(
                b.Id,
                b.MedicineId,
                b.MedicineName,
                b.Sku,
                b.BatchNumber,
                b.AvailableQuantity,
                b.ExpiryDate,
                b.ExpiryDate.DayNumber - businessDate.DayNumber))
            .ToList();

        return new NearExpiryListResponse(items, items.Count);
    }

    public async Task<ExpiredStockListResponse> GetExpiredStockAsync(CancellationToken cancellationToken)
    {
        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);
        var expiryCutoff = GetExpiryCutoffDate();

        var rows = await dbContext.Batches
            .AsNoTracking()
            .Where(b => b.AvailableQuantity > 0 && b.ExpiryDate <= expiryCutoff)
            .OrderBy(b => b.ExpiryDate)
            .ThenBy(b => b.Id)
            .Select(b => new
            {
                b.Id,
                b.MedicineId,
                MedicineName = b.Medicine.Name,
                b.Medicine.Sku,
                b.BatchNumber,
                b.AvailableQuantity,
                b.ExpiryDate,
                b.PurchasePrice
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(b => new ExpiredBatchItemDto(
                b.Id,
                b.MedicineId,
                b.MedicineName,
                b.Sku,
                b.BatchNumber,
                b.AvailableQuantity,
                b.ExpiryDate,
                Math.Max(0, businessDate.DayNumber - b.ExpiryDate.DayNumber),
                Math.Round(b.AvailableQuantity * b.PurchasePrice, 2, MidpointRounding.AwayFromZero)))
            .ToList();

        return new ExpiredStockListResponse(items, items.Count);
    }

    public async Task<PagedResponse<BatchSummaryResponse>> GetBatchesAsync(
        BatchQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var expiryCutoff = GetExpiryCutoffDate();
        var query = dbContext.Batches.AsNoTracking();

        if (queryParameters.MedicineId.HasValue)
        {
            query = query.Where(b => b.MedicineId == queryParameters.MedicineId.Value);
        }

        if (!queryParameters.IncludeDepleted)
        {
            query = query.Where(b => b.AvailableQuantity > 0);
        }

        if (queryParameters.ExpiredOnly)
        {
            query = query.Where(b => b.ExpiryDate <= expiryCutoff);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(b =>
                b.BatchNumber.ToLower().Contains(term) ||
                b.Medicine.Name.ToLower().Contains(term) ||
                b.Medicine.Sku.ToLower().Contains(term));
        }

        query = query.OrderBy(b => b.ExpiryDate).ThenBy(b => b.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            b => new BatchSummaryResponse(
                b.Id,
                b.MedicineId,
                b.Medicine.Name,
                b.Medicine.Sku,
                b.BatchNumber,
                b.ManufacturingDate,
                b.ExpiryDate,
                b.PurchasePrice,
                b.SellingPrice,
                b.InitialQuantity,
                b.AvailableQuantity,
                b.ExpiryDate <= expiryCutoff,
                b.CreatedAt),
            cancellationToken);
    }

    public async Task<BatchDetailResponse> GetBatchByIdAsync(int id, CancellationToken cancellationToken)
    {
        var expiryCutoff = GetExpiryCutoffDate();

        var batch = await dbContext.Batches
            .AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new
            {
                b.Id,
                b.MedicineId,
                MedicineName = b.Medicine.Name,
                b.Medicine.Sku,
                b.PurchaseItemId,
                b.BatchNumber,
                b.ManufacturingDate,
                b.ExpiryDate,
                b.PurchasePrice,
                b.SellingPrice,
                b.InitialQuantity,
                b.AvailableQuantity,
                b.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Batch with ID {id} was not found.");

        var recentTransactions = await dbContext.StockTransactions
            .AsNoTracking()
            .Where(st => st.BatchId == id)
            .OrderByDescending(st => st.CreatedAt)
            .ThenByDescending(st => st.Id)
            .Take(50)
            .Select(st => new StockTransactionResponse(
                st.Id,
                st.MedicineId,
                st.Medicine.Name,
                st.BatchId,
                st.Batch.BatchNumber,
                st.TransactionType.ToString(),
                st.QuantityIn,
                st.QuantityOut,
                st.BalanceAfter,
                st.ReferenceType,
                st.ReferenceId,
                st.Reason,
                st.CreatedAt,
                st.CreatedBy))
            .ToListAsync(cancellationToken);

        return new BatchDetailResponse(
            batch.Id,
            batch.MedicineId,
            batch.MedicineName,
            batch.Sku,
            batch.PurchaseItemId,
            batch.BatchNumber,
            batch.ManufacturingDate,
            batch.ExpiryDate,
            batch.PurchasePrice,
            batch.SellingPrice,
            batch.InitialQuantity,
            batch.AvailableQuantity,
            batch.ExpiryDate <= expiryCutoff,
            batch.CreatedAt,
            recentTransactions);
    }

    public async Task<StockTransactionResponse> AdjustStockAsync(
        CreateStockAdjustmentRequest request,
        string userId,
        CancellationToken cancellationToken)
    {
        if (request.TransactionType is not (
            StockTransactionType.AdjustmentIn
            or StockTransactionType.AdjustmentOut
            or StockTransactionType.ExpiryWriteOff))
        {
            throw new BadRequestException(
                "Stock adjustments only support AdjustmentIn, AdjustmentOut, or ExpiryWriteOff.");
        }

        var reason = request.Reason.Trim();
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        var batch = await dbContext.Batches
            .AsNoTracking()
            .Where(b => b.Id == request.BatchId)
            .Select(b => new
            {
                b.Id,
                b.MedicineId,
                MedicineName = b.Medicine.Name,
                b.BatchNumber,
                b.ExpiryDate,
                b.AvailableQuantity
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Batch with ID {request.BatchId} was not found.");

        if (request.TransactionType == StockTransactionType.ExpiryWriteOff
            && !BusinessClock.IsBatchExpired(batch.ExpiryDate, businessDate, _pharmacyOptions.AllowSaleOnExpiryDate))
        {
            throw new UnprocessableEntityException(
                $"Batch '{batch.BatchNumber}' is not expired (ExpiryDate: {batch.ExpiryDate:yyyy-MM-dd}); ExpiryWriteOff is only valid for expired stock.");
        }

        int quantityIn = 0;
        int quantityOut = 0;

        if (request.TransactionType == StockTransactionType.AdjustmentIn)
        {
            quantityIn = request.Quantity;
            await dbContext.Batches
                .Where(b => b.Id == request.BatchId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(b => b.AvailableQuantity, b => b.AvailableQuantity + request.Quantity),
                    cancellationToken);
        }
        else
        {
            quantityOut = request.Quantity;
            var updated = await dbContext.Batches
                .Where(b => b.Id == request.BatchId && b.AvailableQuantity >= request.Quantity)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(b => b.AvailableQuantity, b => b.AvailableQuantity - request.Quantity),
                    cancellationToken);

            if (updated == 0)
            {
                throw new ConflictException(
                    $"Insufficient stock on batch '{batch.BatchNumber}'. Available: {batch.AvailableQuantity}, Requested deduction: {request.Quantity}.");
            }
        }

        var balanceAfter = await dbContext.Batches
            .AsNoTracking()
            .Where(b => b.Id == request.BatchId)
            .Select(b => b.AvailableQuantity)
            .FirstAsync(cancellationToken);

        var ledgerEntry = new StockTransaction
        {
            MedicineId = batch.MedicineId,
            BatchId = batch.Id,
            TransactionType = request.TransactionType,
            QuantityIn = quantityIn,
            QuantityOut = quantityOut,
            BalanceAfter = balanceAfter,
            ReferenceType = "Adjustment",
            ReferenceId = batch.Id,
            Reason = reason,
            CreatedAt = utcNow,
            CreatedBy = userId
        };

        dbContext.StockTransactions.Add(ledgerEntry);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.LogAsync(
            userId,
            $"Stock{request.TransactionType}",
            "Batch",
            batch.Id.ToString(),
            $"Batch '{batch.BatchNumber}' adjusted ({request.TransactionType}) by {request.Quantity}; BalanceAfter={balanceAfter}. Reason: {reason}",
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new StockTransactionResponse(
            ledgerEntry.Id,
            batch.MedicineId,
            batch.MedicineName,
            batch.Id,
            batch.BatchNumber,
            ledgerEntry.TransactionType.ToString(),
            ledgerEntry.QuantityIn,
            ledgerEntry.QuantityOut,
            ledgerEntry.BalanceAfter,
            ledgerEntry.ReferenceType,
            ledgerEntry.ReferenceId,
            ledgerEntry.Reason,
            ledgerEntry.CreatedAt,
            ledgerEntry.CreatedBy);
    }

    public async Task<PagedResponse<StockTransactionResponse>> GetTransactionsAsync(
        StockTransactionQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.StockTransactions.AsNoTracking();

        if (queryParameters.MedicineId.HasValue)
        {
            query = query.Where(st => st.MedicineId == queryParameters.MedicineId.Value);
        }

        if (queryParameters.BatchId.HasValue)
        {
            query = query.Where(st => st.BatchId == queryParameters.BatchId.Value);
        }

        if (queryParameters.TransactionType.HasValue)
        {
            query = query.Where(st => st.TransactionType == queryParameters.TransactionType.Value);
        }

        if (queryParameters.FromDate.HasValue)
        {
            query = query.Where(st => st.CreatedAt >= queryParameters.FromDate.Value);
        }

        if (queryParameters.ToDate.HasValue)
        {
            query = query.Where(st => st.CreatedAt <= queryParameters.ToDate.Value);
        }

        query = query.OrderByDescending(st => st.CreatedAt).ThenByDescending(st => st.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            st => new StockTransactionResponse(
                st.Id,
                st.MedicineId,
                st.Medicine.Name,
                st.BatchId,
                st.Batch.BatchNumber,
                st.TransactionType.ToString(),
                st.QuantityIn,
                st.QuantityOut,
                st.BalanceAfter,
                st.ReferenceType,
                st.ReferenceId,
                st.Reason,
                st.CreatedAt,
                st.CreatedBy),
            cancellationToken);
    }

    private DateOnly GetExpiryCutoffDate()
    {
        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);
        return _pharmacyOptions.AllowSaleOnExpiryDate ? businessDate.AddDays(-1) : businessDate;
    }
}
