using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Medicines;

namespace PharmacyManagement.API.Services.Interfaces;

public interface IMedicineService
{
    Task<PagedResponse<MedicineSummaryResponse>> GetMedicinesAsync(MedicineQueryParameters query, CancellationToken cancellationToken);

    Task<IReadOnlyList<MedicineSummaryResponse>> SearchMedicinesAsync(string term, int limit, CancellationToken cancellationToken);

    Task<MedicineResponse> GetMedicineByIdAsync(int id, CancellationToken cancellationToken);

    Task<MedicineStockDetailsResponse> GetMedicineStockAsync(int id, CancellationToken cancellationToken);

    Task<MedicineResponse> CreateMedicineAsync(CreateMedicineRequest request, CancellationToken cancellationToken);

    Task<MedicineResponse> UpdateMedicineAsync(int id, UpdateMedicineRequest request, CancellationToken cancellationToken);

    Task DeactivateMedicineAsync(int id, CancellationToken cancellationToken);
}
