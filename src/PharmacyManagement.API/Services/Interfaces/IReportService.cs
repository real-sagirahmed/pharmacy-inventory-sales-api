using PharmacyManagement.API.DTOs.Inventory;
using PharmacyManagement.API.DTOs.Reports;

namespace PharmacyManagement.API.Services.Interfaces;

public interface IReportService
{
    Task<DashboardSummaryResponse> GetDashboardAsync(
        string? restrictToUserId,
        bool includeCostMetrics,
        CancellationToken cancellationToken);

    Task<DailySalesReportResponse> GetDailySalesAsync(
        DateOnly? date,
        string? restrictToUserId,
        CancellationToken cancellationToken);

    Task<MonthlySalesReportResponse> GetMonthlySalesAsync(
        int? year,
        int? month,
        CancellationToken cancellationToken);

    Task<PurchaseReportResponse> GetPurchaseReportAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? supplierId,
        CancellationToken cancellationToken);

    Task<ProfitLossReportResponse> GetProfitLossAsync(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken);

    Task<LowStockListResponse> GetLowStockReportAsync(CancellationToken cancellationToken);

    Task<ExpiryReportResponse> GetExpiryReportAsync(int? days, CancellationToken cancellationToken);

    Task<InventoryValuationResponse> GetInventoryValuationAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<TopSellingMedicineDto>> GetTopSellingAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int limit,
        CancellationToken cancellationToken);
}
