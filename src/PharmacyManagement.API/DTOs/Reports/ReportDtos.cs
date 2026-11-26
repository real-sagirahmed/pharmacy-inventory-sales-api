namespace PharmacyManagement.API.DTOs.Reports;

public record DashboardSummaryResponse(
    DateOnly BusinessDate,
    int TodaySalesCount,
    decimal TodayGrossSales,
    decimal TodayNetSales,
    decimal TodayPaymentsCollected,
    decimal TotalOutstandingDue,
    int ActiveMedicinesCount,
    int LowStockCount,
    int NearExpiryBatchCount,
    int ExpiredBatchCount,
    decimal? TotalInventoryCostValue,
    decimal TotalInventoryRetailValue
);

public record DailySalesReportResponse(
    DateOnly Date,
    int SalesCount,
    decimal GrossSales,
    decimal TotalDiscounts,
    decimal TotalTax,
    decimal TotalRefunds,
    decimal NetSales,
    decimal TotalPaid,
    decimal TotalDue
);

public record MonthlySalesDayDto(
    DateOnly Date,
    int SalesCount,
    decimal NetSales,
    decimal TotalPaid
);

public record MonthlySalesReportResponse(
    int Year,
    int Month,
    int TotalSalesCount,
    decimal GrossSales,
    decimal TotalDiscounts,
    decimal TotalTax,
    decimal TotalRefunds,
    decimal NetSales,
    IReadOnlyList<MonthlySalesDayDto> DailyBreakdown
);

public record PurchaseReportItemDto(
    int PurchaseId,
    string InvoiceNumber,
    string? GrnNumber,
    int SupplierId,
    string SupplierName,
    DateTime PurchaseDate,
    DateTime? ReceivedAt,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount
);

public record PurchaseReportResponse(
    DateTime? FromDate,
    DateTime? ToDate,
    int TotalPurchases,
    decimal TotalAmount,
    decimal TotalPaid,
    decimal TotalPayable,
    IReadOnlyList<PurchaseReportItemDto> Items
);

public record ProfitLossReportResponse(
    DateTime? FromDate,
    DateTime? ToDate,
    int SalesCount,
    decimal GrossPreTaxSales,
    decimal TotalDiscounts,
    decimal PreTaxReturns,
    decimal NetSalesRevenue,
    decimal CostOfGoodsSold,
    decimal GrossProfit,
    decimal GrossProfitMarginPercent,
    decimal TotalTaxCollected,
    decimal ExpiredStockCostValue
);

public record ExpiryReportBatchDto(
    int BatchId,
    int MedicineId,
    string MedicineName,
    string Sku,
    string BatchNumber,
    DateOnly ExpiryDate,
    int DaysToExpiry,
    int AvailableQuantity,
    decimal CostValue,
    decimal RetailValue,
    string Status
);

public record ExpiryReportResponse(
    DateOnly BusinessDate,
    int ThresholdDays,
    int ExpiredBatchCount,
    int NearExpiryBatchCount,
    decimal TotalExpiredCostValue,
    decimal TotalNearExpiryCostValue,
    IReadOnlyList<ExpiryReportBatchDto> Items
);

public record MedicineValuationDto(
    int MedicineId,
    string MedicineName,
    string Sku,
    string Category,
    int SellableQuantity,
    decimal SellableCostValue,
    decimal SellableRetailValue,
    decimal PotentialProfit,
    int ExpiredQuantity,
    decimal ExpiredCostValue
);

public record InventoryValuationResponse(
    DateOnly BusinessDate,
    int TotalSellableUnits,
    decimal TotalSellableCostValue,
    decimal TotalSellableRetailValue,
    decimal TotalPotentialGrossProfit,
    int TotalExpiredUnits,
    decimal TotalExpiredCostValue,
    IReadOnlyList<MedicineValuationDto> Medicines
);

public record TopSellingMedicineDto(
    int MedicineId,
    string MedicineName,
    string Sku,
    string Category,
    int NetQuantitySold,
    decimal GrossRevenue
);
