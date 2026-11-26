using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Inventory;

namespace PharmacyManagement.API.Services.Interfaces;

public interface IInventoryService
{
    Task<PagedResponse<MedicineStockSummaryDto>> GetCurrentStockAsync(
        StockQueryParameters query,
        CancellationToken cancellationToken);

    Task<LowStockListResponse> GetLowStockAsync(CancellationToken cancellationToken);

    Task<NearExpiryListResponse> GetNearExpiryAsync(int? days, CancellationToken cancellationToken);

    Task<ExpiredStockListResponse> GetExpiredStockAsync(CancellationToken cancellationToken);

    Task<PagedResponse<BatchSummaryResponse>> GetBatchesAsync(
        BatchQueryParameters query,
        CancellationToken cancellationToken);

    Task<BatchDetailResponse> GetBatchByIdAsync(int id, CancellationToken cancellationToken);

    Task<StockTransactionResponse> AdjustStockAsync(
        CreateStockAdjustmentRequest request,
        string userId,
        CancellationToken cancellationToken);

    Task<PagedResponse<StockTransactionResponse>> GetTransactionsAsync(
        StockTransactionQueryParameters query,
        CancellationToken cancellationToken);
}
