using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Sales;

namespace PharmacyManagement.API.Services.Interfaces;

public record CreateSaleOutcome(SaleResponse Sale, bool IsIdempotentReplay);

public interface ISaleService
{
    Task<CreateSaleOutcome> CreateSaleAsync(
        CreateSaleRequest request,
        string? headerIdempotencyKey,
        string userId,
        CancellationToken cancellationToken);

    Task<PagedResponse<SaleSummaryResponse>> GetSalesAsync(
        SaleQueryParameters query,
        string? restrictToUserId,
        CancellationToken cancellationToken);

    Task<SaleResponse> GetSaleByIdAsync(
        int id,
        string? restrictToUserId,
        CancellationToken cancellationToken);

    Task<SaleInvoiceResponse> GetSaleInvoiceAsync(
        int id,
        string? restrictToUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<SaleAllocationDto>> GetSaleAllocationsAsync(
        int id,
        string? restrictToUserId,
        CancellationToken cancellationToken);

    Task<SaleResponse> RecordPaymentAsync(
        int id,
        RecordSalePaymentRequest request,
        string userId,
        string? restrictToUserId,
        CancellationToken cancellationToken);

    Task<SaleReturnResponse> CreateReturnAsync(
        int id,
        CreateSaleReturnRequest request,
        string userId,
        CancellationToken cancellationToken);
}
