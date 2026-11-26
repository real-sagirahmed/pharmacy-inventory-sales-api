using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Customers;

namespace PharmacyManagement.API.Services.Interfaces;

public interface ICustomerService
{
    Task<PagedResponse<CustomerResponse>> GetCustomersAsync(CustomerQueryParameters query, CancellationToken cancellationToken);

    Task<CustomerResponse> GetCustomerByIdAsync(int id, CancellationToken cancellationToken);

    Task<CustomerResponse> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken);

    Task<CustomerResponse> UpdateCustomerAsync(int id, UpdateCustomerRequest request, CancellationToken cancellationToken);

    Task<PagedResponse<CustomerSaleHistoryItemDto>> GetCustomerSalesAsync(
        int customerId,
        PaginationQueryParameters query,
        string? restrictToUserId,
        CancellationToken cancellationToken);
}
