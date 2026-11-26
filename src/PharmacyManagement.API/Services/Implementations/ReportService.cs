using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PharmacyManagement.API.Configuration;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Inventory;
using PharmacyManagement.API.DTOs.Reports;
using PharmacyManagement.API.Enums;
using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Services.Implementations;

public sealed class ReportService(
    ApplicationDbContext dbContext,
    IInventoryService inventoryService,
    IOptions<PharmacyOptions> pharmacyOptions,
    TimeProvider timeProvider) : IReportService
{
    private readonly PharmacyOptions _pharmacyOptions = pharmacyOptions.Value;

    public async Task<DashboardSummaryResponse> GetDashboardAsync(
        string? restrictToUserId,
        bool includeCostMetrics,
        CancellationToken cancellationToken)
    {
        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);
        var expiryCutoff = GetExpiryCutoffDate(businessDate);
        var nearExpiryEnd = businessDate.AddDays(_pharmacyOptions.NearExpiryThresholdDays);

        var dayStartUtc = businessDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEndUtc = dayStartUtc.AddDays(1);

        var salesQuery = dbContext.Sales
            .AsNoTracking()
            .Where(s => s.Status != SaleStatus.Cancelled);

        if (!string.IsNullOrWhiteSpace(restrictToUserId))
        {
            salesQuery = salesQuery.Where(s => s.CreatedBy == restrictToUserId);
        }

        var todaySales = await salesQuery
            .Where(s => s.SaleDate >= dayStartUtc && s.SaleDate < dayEndUtc)
            .Select(s => new
            {
                s.SubTotal,
                s.DiscountAmount,
                s.TaxAmount,
                s.GrandTotal,
                s.PaidAmount
            })
            .ToListAsync(cancellationToken);

        var todaySaleIdsQuery = salesQuery
            .Where(s => s.SaleDate >= dayStartUtc && s.SaleDate < dayEndUtc)
            .Select(s => s.Id);

        var todayRefunds = await dbContext.SaleReturns
            .AsNoTracking()
            .Where(sr => sr.ReturnDate >= dayStartUtc && sr.ReturnDate < dayEndUtc)
            .Where(sr => string.IsNullOrWhiteSpace(restrictToUserId) || todaySaleIdsQuery.Contains(sr.SaleId) || sr.Sale.CreatedBy == restrictToUserId)
            .Select(sr => sr.TotalRefundAmount)
            .ToListAsync(cancellationToken);

        var outstandingDues = await salesQuery
            .Where(s => s.DueAmount > 0m)
            .Select(s => s.DueAmount)
            .ToListAsync(cancellationToken);

        var activeMedicinesCount = await dbContext.Medicines
            .AsNoTracking()
            .CountAsync(m => m.IsActive, cancellationToken);

        var lowStock = await inventoryService.GetLowStockAsync(cancellationToken);

        var batches = await dbContext.Batches
            .AsNoTracking()
            .Where(b => b.AvailableQuantity > 0)
            .Select(b => new
            {
                b.ExpiryDate,
                b.AvailableQuantity,
                b.PurchasePrice,
                b.SellingPrice
            })
            .ToListAsync(cancellationToken);

        var sellableBatches = batches.Where(b => b.ExpiryDate > expiryCutoff).ToList();
        var expiredBatches = batches.Where(b => b.ExpiryDate <= expiryCutoff).ToList();
        var nearExpiryCount = sellableBatches.Count(b => b.ExpiryDate <= nearExpiryEnd);

        decimal totalCostValue = sellableBatches.Sum(b => Math.Round(b.AvailableQuantity * b.PurchasePrice, 2, MidpointRounding.AwayFromZero));
        decimal totalRetailValue = sellableBatches.Sum(b => Math.Round(b.AvailableQuantity * b.SellingPrice, 2, MidpointRounding.AwayFromZero));

        var todayGross = todaySales.Sum(s => s.GrandTotal);
        var todayRefundSum = todayRefunds.Sum();

        return new DashboardSummaryResponse(
            businessDate,
            todaySales.Count,
            todayGross,
            Math.Max(0m, todayGross - todayRefundSum),
            todaySales.Sum(s => s.PaidAmount),
            outstandingDues.Sum(),
            activeMedicinesCount,
            lowStock.TotalCount,
            nearExpiryCount,
            expiredBatches.Count,
            includeCostMetrics ? totalCostValue : null,
            totalRetailValue);
    }

    public async Task<DailySalesReportResponse> GetDailySalesAsync(
        DateOnly? date,
        string? restrictToUserId,
        CancellationToken cancellationToken)
    {
        var targetDate = date ?? BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);
        var startUtc = targetDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var endUtc = startUtc.AddDays(1);

        var query = dbContext.Sales
            .AsNoTracking()
            .Where(s => s.Status != SaleStatus.Cancelled && s.SaleDate >= startUtc && s.SaleDate < endUtc);

        if (!string.IsNullOrWhiteSpace(restrictToUserId))
        {
            query = query.Where(s => s.CreatedBy == restrictToUserId);
        }

        var sales = await query
            .Select(s => new
            {
                s.Id,
                s.SubTotal,
                s.DiscountAmount,
                s.TaxAmount,
                s.GrandTotal,
                s.PaidAmount,
                s.DueAmount
            })
            .ToListAsync(cancellationToken);

        var returnsQuery = dbContext.SaleReturns
            .AsNoTracking()
            .Where(sr => sr.ReturnDate >= startUtc && sr.ReturnDate < endUtc);

        if (!string.IsNullOrWhiteSpace(restrictToUserId))
        {
            returnsQuery = returnsQuery.Where(sr => sr.Sale.CreatedBy == restrictToUserId);
        }

        var refunds = await returnsQuery
            .Select(sr => sr.TotalRefundAmount)
            .ToListAsync(cancellationToken);

        var gross = sales.Sum(s => s.GrandTotal);
        var totalRefunds = refunds.Sum();

        return new DailySalesReportResponse(
            targetDate,
            sales.Count,
            gross,
            sales.Sum(s => s.DiscountAmount),
            sales.Sum(s => s.TaxAmount),
            totalRefunds,
            Math.Max(0m, gross - totalRefunds),
            sales.Sum(s => s.PaidAmount),
            sales.Sum(s => s.DueAmount));
    }

    public async Task<MonthlySalesReportResponse> GetMonthlySalesAsync(
        int? year,
        int? month,
        CancellationToken cancellationToken)
    {
        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);
        var targetYear = year ?? businessDate.Year;
        var targetMonth = month ?? businessDate.Month;

        if (targetYear < 2000 || targetYear > 2100 || targetMonth < 1 || targetMonth > 12)
        {
            throw new BadRequestException("Invalid year or month parameter.");
        }

        var startUtc = new DateTime(targetYear, targetMonth, 1, 0, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddMonths(1);

        var sales = await dbContext.Sales
            .AsNoTracking()
            .Where(s => s.Status != SaleStatus.Cancelled && s.SaleDate >= startUtc && s.SaleDate < endUtc)
            .Select(s => new
            {
                s.SaleDate,
                s.SubTotal,
                s.DiscountAmount,
                s.TaxAmount,
                s.GrandTotal,
                s.PaidAmount
            })
            .ToListAsync(cancellationToken);

        var returns = await dbContext.SaleReturns
            .AsNoTracking()
            .Where(sr => sr.ReturnDate >= startUtc && sr.ReturnDate < endUtc)
            .Select(sr => new { sr.ReturnDate, sr.TotalRefundAmount })
            .ToListAsync(cancellationToken);

        var refundsByDay = returns
            .GroupBy(r => DateOnly.FromDateTime(r.ReturnDate))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalRefundAmount));

        var dailyBreakdown = sales
            .GroupBy(s => DateOnly.FromDateTime(s.SaleDate))
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var dayGross = g.Sum(x => x.GrandTotal);
                var dayRefund = refundsByDay.GetValueOrDefault(g.Key, 0m);
                return new MonthlySalesDayDto(
                    g.Key,
                    g.Count(),
                    Math.Max(0m, dayGross - dayRefund),
                    g.Sum(x => x.PaidAmount));
            })
            .ToList();

        var totalGross = sales.Sum(s => s.GrandTotal);
        var totalRefunds = returns.Sum(r => r.TotalRefundAmount);

        return new MonthlySalesReportResponse(
            targetYear,
            targetMonth,
            sales.Count,
            totalGross,
            sales.Sum(s => s.DiscountAmount),
            sales.Sum(s => s.TaxAmount),
            totalRefunds,
            Math.Max(0m, totalGross - totalRefunds),
            dailyBreakdown);
    }

    public async Task<PurchaseReportResponse> GetPurchaseReportAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? supplierId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Purchases
            .AsNoTracking()
            .Where(p => p.Status == PurchaseStatus.Received);

        if (fromDate.HasValue)
        {
            query = query.Where(p => p.PurchaseDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(p => p.PurchaseDate <= toDate.Value);
        }

        if (supplierId.HasValue)
        {
            query = query.Where(p => p.SupplierId == supplierId.Value);
        }

        var items = await query
            .OrderByDescending(p => p.PurchaseDate)
            .ThenByDescending(p => p.Id)
            .Select(p => new PurchaseReportItemDto(
                p.Id,
                p.InvoiceNumber,
                p.GrnNumber,
                p.SupplierId,
                p.Supplier.Name,
                p.PurchaseDate,
                p.ReceivedAt,
                p.SubTotal,
                p.DiscountAmount,
                p.TaxAmount,
                p.GrandTotal,
                p.PaidAmount))
            .ToListAsync(cancellationToken);

        var totalAmount = items.Sum(i => i.GrandTotal);
        var totalPaid = items.Sum(i => i.PaidAmount);

        return new PurchaseReportResponse(
            fromDate,
            toDate,
            items.Count,
            totalAmount,
            totalPaid,
            Math.Max(0m, totalAmount - totalPaid),
            items);
    }

    public async Task<ProfitLossReportResponse> GetProfitLossAsync(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var salesQuery = dbContext.Sales
            .AsNoTracking()
            .Where(s => s.Status != SaleStatus.Cancelled);

        if (fromDate.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.SaleDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.SaleDate <= toDate.Value);
        }

        var sales = await salesQuery
            .Select(s => new
            {
                s.Id,
                s.SubTotal,
                s.DiscountAmount,
                s.TaxRatePercent,
                s.TaxAmount
            })
            .ToListAsync(cancellationToken);

        var saleIds = sales.Select(s => s.Id).ToList();

        var allocations = saleIds.Count == 0
            ? []
            : await dbContext.SaleItemBatchAllocations
                .AsNoTracking()
                .Where(a => saleIds.Contains(a.SaleItem.SaleId))
                .Select(a => new
                {
                    a.Quantity,
                    a.ReturnedQuantity,
                    a.UnitCost
                })
                .ToListAsync(cancellationToken);

        var returnsQuery = dbContext.SaleReturns
            .AsNoTracking()
            .AsQueryable();

        if (fromDate.HasValue)
        {
            returnsQuery = returnsQuery.Where(sr => sr.ReturnDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            returnsQuery = returnsQuery.Where(sr => sr.ReturnDate <= toDate.Value);
        }

        var returns = await returnsQuery
            .Select(sr => new
            {
                sr.TotalRefundAmount,
                sr.Sale.TaxRatePercent
            })
            .ToListAsync(cancellationToken);

        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);
        var expiryCutoff = GetExpiryCutoffDate(businessDate);
        var expiredStockRows = await dbContext.Batches
            .AsNoTracking()
            .Where(b => b.AvailableQuantity > 0 && b.ExpiryDate <= expiryCutoff)
            .Select(b => new { b.AvailableQuantity, b.PurchasePrice })
            .ToListAsync(cancellationToken);

        var grossPreTaxSales = sales.Sum(s => s.SubTotal);
        var totalDiscounts = sales.Sum(s => s.DiscountAmount);
        var totalTaxCollected = sales.Sum(s => s.TaxAmount);

        var preTaxReturns = returns.Sum(r =>
            r.TaxRatePercent > 0m
                ? Math.Round(r.TotalRefundAmount / (1m + r.TaxRatePercent / 100m), 2, MidpointRounding.AwayFromZero)
                : r.TotalRefundAmount);

        var netSalesRevenue = Math.Max(0m, (grossPreTaxSales - totalDiscounts) - preTaxReturns);

        var cogs = Math.Round(
            allocations.Sum(a => (a.Quantity - a.ReturnedQuantity) * a.UnitCost),
            2,
            MidpointRounding.AwayFromZero);

        var grossProfit = netSalesRevenue - cogs;
        var marginPercent = netSalesRevenue > 0m
            ? Math.Round((grossProfit / netSalesRevenue) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        var expiredCostValue = expiredStockRows.Sum(b =>
            Math.Round(b.AvailableQuantity * b.PurchasePrice, 2, MidpointRounding.AwayFromZero));

        return new ProfitLossReportResponse(
            fromDate,
            toDate,
            sales.Count,
            grossPreTaxSales,
            totalDiscounts,
            preTaxReturns,
            netSalesRevenue,
            cogs,
            grossProfit,
            marginPercent,
            totalTaxCollected,
            expiredCostValue);
    }

    public Task<LowStockListResponse> GetLowStockReportAsync(CancellationToken cancellationToken)
        => inventoryService.GetLowStockAsync(cancellationToken);

    public async Task<ExpiryReportResponse> GetExpiryReportAsync(int? days, CancellationToken cancellationToken)
    {
        var thresholdDays = days ?? _pharmacyOptions.NearExpiryThresholdDays;
        if (thresholdDays < 1 || thresholdDays > 730)
        {
            throw new BadRequestException("Days threshold must be between 1 and 730.");
        }

        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);
        var expiryCutoff = GetExpiryCutoffDate(businessDate);
        var windowEnd = businessDate.AddDays(thresholdDays);

        var rows = await dbContext.Batches
            .AsNoTracking()
            .Where(b => b.AvailableQuantity > 0 && b.ExpiryDate <= windowEnd)
            .OrderBy(b => b.ExpiryDate)
            .ThenBy(b => b.Id)
            .Select(b => new
            {
                b.Id,
                b.MedicineId,
                MedicineName = b.Medicine.Name,
                b.Medicine.Sku,
                b.BatchNumber,
                b.ExpiryDate,
                b.AvailableQuantity,
                b.PurchasePrice,
                b.SellingPrice
            })
            .ToListAsync(cancellationToken);

        var items = rows.Select(b =>
        {
            var isExpired = b.ExpiryDate <= expiryCutoff;
            var daysDiff = b.ExpiryDate.DayNumber - businessDate.DayNumber;
            var costValue = Math.Round(b.AvailableQuantity * b.PurchasePrice, 2, MidpointRounding.AwayFromZero);
            var retailValue = Math.Round(b.AvailableQuantity * b.SellingPrice, 2, MidpointRounding.AwayFromZero);

            return new ExpiryReportBatchDto(
                b.Id,
                b.MedicineId,
                b.MedicineName,
                b.Sku,
                b.BatchNumber,
                b.ExpiryDate,
                daysDiff,
                b.AvailableQuantity,
                costValue,
                retailValue,
                isExpired ? "Expired" : "NearExpiry");
        }).ToList();

        var expiredItems = items.Where(i => i.Status == "Expired").ToList();
        var nearExpiryItems = items.Where(i => i.Status == "NearExpiry").ToList();

        return new ExpiryReportResponse(
            businessDate,
            thresholdDays,
            expiredItems.Count,
            nearExpiryItems.Count,
            expiredItems.Sum(i => i.CostValue),
            nearExpiryItems.Sum(i => i.CostValue),
            items);
    }

    public async Task<InventoryValuationResponse> GetInventoryValuationAsync(CancellationToken cancellationToken)
    {
        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);
        var expiryCutoff = GetExpiryCutoffDate(businessDate);

        var batchRows = await dbContext.Batches
            .AsNoTracking()
            .Where(b => b.AvailableQuantity > 0)
            .Select(b => new
            {
                b.MedicineId,
                MedicineName = b.Medicine.Name,
                b.Medicine.Sku,
                CategoryName = b.Medicine.Category.Name,
                b.ExpiryDate,
                b.AvailableQuantity,
                b.PurchasePrice,
                b.SellingPrice
            })
            .ToListAsync(cancellationToken);

        var medicines = batchRows
            .GroupBy(b => new { b.MedicineId, b.MedicineName, b.Sku, b.CategoryName })
            .OrderBy(g => g.Key.MedicineName)
            .Select(g =>
            {
                var sellable = g.Where(x => x.ExpiryDate > expiryCutoff).ToList();
                var expired = g.Where(x => x.ExpiryDate <= expiryCutoff).ToList();

                var sellableQty = sellable.Sum(x => x.AvailableQuantity);
                var sellableCost = sellable.Sum(x => Math.Round(x.AvailableQuantity * x.PurchasePrice, 2, MidpointRounding.AwayFromZero));
                var sellableRetail = sellable.Sum(x => Math.Round(x.AvailableQuantity * x.SellingPrice, 2, MidpointRounding.AwayFromZero));

                var expiredQty = expired.Sum(x => x.AvailableQuantity);
                var expiredCost = expired.Sum(x => Math.Round(x.AvailableQuantity * x.PurchasePrice, 2, MidpointRounding.AwayFromZero));

                return new MedicineValuationDto(
                    g.Key.MedicineId,
                    g.Key.MedicineName,
                    g.Key.Sku,
                    g.Key.CategoryName,
                    sellableQty,
                    sellableCost,
                    sellableRetail,
                    sellableRetail - sellableCost,
                    expiredQty,
                    expiredCost);
            })
            .ToList();

        var totalSellableUnits = medicines.Sum(m => m.SellableQuantity);
        var totalSellableCost = medicines.Sum(m => m.SellableCostValue);
        var totalSellableRetail = medicines.Sum(m => m.SellableRetailValue);

        return new InventoryValuationResponse(
            businessDate,
            totalSellableUnits,
            totalSellableCost,
            totalSellableRetail,
            totalSellableRetail - totalSellableCost,
            medicines.Sum(m => m.ExpiredQuantity),
            medicines.Sum(m => m.ExpiredCostValue),
            medicines);
    }

    public async Task<IReadOnlyList<TopSellingMedicineDto>> GetTopSellingAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int limit,
        CancellationToken cancellationToken)
    {
        var clampedLimit = Math.Clamp(limit, 1, 100);

        var query = dbContext.SaleItems
            .AsNoTracking()
            .Where(si => si.Sale.Status != SaleStatus.Cancelled);

        if (fromDate.HasValue)
        {
            query = query.Where(si => si.Sale.SaleDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(si => si.Sale.SaleDate <= toDate.Value);
        }

        var rows = await query
            .Select(si => new
            {
                si.MedicineId,
                MedicineName = si.Medicine.Name,
                si.Medicine.Sku,
                CategoryName = si.Medicine.Category.Name,
                si.Quantity,
                si.ReturnedQuantity,
                si.UnitPrice
            })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => new { r.MedicineId, r.MedicineName, r.Sku, r.CategoryName })
            .Select(g =>
            {
                var netQty = g.Sum(x => x.Quantity - x.ReturnedQuantity);
                var revenue = g.Sum(x => Math.Round((x.Quantity - x.ReturnedQuantity) * x.UnitPrice, 2, MidpointRounding.AwayFromZero));
                return new TopSellingMedicineDto(
                    g.Key.MedicineId,
                    g.Key.MedicineName,
                    g.Key.Sku,
                    g.Key.CategoryName,
                    netQty,
                    revenue);
            })
            .Where(x => x.NetQuantitySold > 0)
            .OrderByDescending(x => x.NetQuantitySold)
            .ThenByDescending(x => x.GrossRevenue)
            .Take(clampedLimit)
            .ToList();
    }

    private DateOnly GetExpiryCutoffDate(DateOnly businessDate)
        => _pharmacyOptions.AllowSaleOnExpiryDate ? businessDate.AddDays(-1) : businessDate;
}
