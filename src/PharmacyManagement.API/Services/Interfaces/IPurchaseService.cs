using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Purchases;

namespace PharmacyManagement.API.Services.Interfaces;

public interface IPurchaseService
{
    Task<PurchaseDetailResponse> CreatePurchaseAsync(
        CreatePurchaseRequest request,
        string userId,
        CancellationToken cancellationToken);

    Task<PagedResponse<PurchaseSummaryResponse>> GetPurchasesAsync(
        PurchaseQueryParameters query,
        CancellationToken cancellationToken);

    Task<PurchaseDetailResponse> GetPurchaseByIdAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PurchaseItemResponse>> GetPurchaseItemsAsync(int id, CancellationToken cancellationToken);

    Task<ReceivePurchaseResponse> ReceivePurchaseAsync(
        int id,
        ReceivePurchaseRequest? request,
        string userId,
        CancellationToken cancellationToken);

    Task<PurchaseSummaryResponse> CancelPurchaseAsync(
        int id,
        CancelPurchaseRequest? request,
        string userId,
        CancellationToken cancellationToken);

    Task<PurchaseDetailResponse> RecordPaymentAsync(
        int id,
        RecordPurchasePaymentRequest request,
        string userId,
        CancellationToken cancellationToken);
}
