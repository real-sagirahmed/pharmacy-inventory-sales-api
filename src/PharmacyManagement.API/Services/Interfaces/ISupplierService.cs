using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Suppliers;

namespace PharmacyManagement.API.Services.Interfaces;

public interface ISupplierService
{
    Task<PagedResponse<SupplierResponse>> GetSuppliersAsync(SupplierQueryParameters query, CancellationToken cancellationToken);

    Task<SupplierResponse> GetSupplierByIdAsync(int id, CancellationToken cancellationToken);

    Task<SupplierResponse> CreateSupplierAsync(CreateSupplierRequest request, CancellationToken cancellationToken);

    Task<SupplierResponse> UpdateSupplierAsync(int id, UpdateSupplierRequest request, CancellationToken cancellationToken);

    Task DeactivateSupplierAsync(int id, CancellationToken cancellationToken);
}
