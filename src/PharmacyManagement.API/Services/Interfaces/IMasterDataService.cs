using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.MasterData;

namespace PharmacyManagement.API.Services.Interfaces;

public interface IMasterDataService
{
    Task<PagedResponse<CategoryResponse>> GetCategoriesAsync(MasterDataQueryParameters query, CancellationToken cancellationToken);
    Task<CategoryResponse> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken);
    Task<CategoryResponse> UpdateCategoryAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken);
    Task DeactivateCategoryAsync(int id, CancellationToken cancellationToken);

    Task<PagedResponse<GenericNameResponse>> GetGenericNamesAsync(MasterDataQueryParameters query, CancellationToken cancellationToken);
    Task<GenericNameResponse> CreateGenericNameAsync(CreateGenericNameRequest request, CancellationToken cancellationToken);
    Task<GenericNameResponse> UpdateGenericNameAsync(int id, UpdateGenericNameRequest request, CancellationToken cancellationToken);
    Task DeactivateGenericNameAsync(int id, CancellationToken cancellationToken);

    Task<PagedResponse<ManufacturerResponse>> GetManufacturersAsync(MasterDataQueryParameters query, CancellationToken cancellationToken);
    Task<ManufacturerResponse> CreateManufacturerAsync(CreateManufacturerRequest request, CancellationToken cancellationToken);
    Task<ManufacturerResponse> UpdateManufacturerAsync(int id, UpdateManufacturerRequest request, CancellationToken cancellationToken);
    Task DeactivateManufacturerAsync(int id, CancellationToken cancellationToken);

    Task<PagedResponse<UnitResponse>> GetUnitsAsync(MasterDataQueryParameters query, CancellationToken cancellationToken);
    Task<UnitResponse> CreateUnitAsync(CreateUnitRequest request, CancellationToken cancellationToken);
    Task<UnitResponse> UpdateUnitAsync(int id, UpdateUnitRequest request, CancellationToken cancellationToken);
    Task DeactivateUnitAsync(int id, CancellationToken cancellationToken);
}
