using System.ComponentModel.DataAnnotations;
using PharmacyManagement.API.DTOs.Common;

namespace PharmacyManagement.API.DTOs.Medicines;

public record CreateMedicineRequest(
    [Required]
    [StringLength(200, MinimumLength = 2)]
    string Name,

    [Required]
    [StringLength(50, MinimumLength = 2)]
    string Sku,

    [Range(1, int.MaxValue)]
    int CategoryId,

    [Range(1, int.MaxValue)]
    int GenericNameId,

    [Range(1, int.MaxValue)]
    int ManufacturerId,

    [Range(1, int.MaxValue)]
    int UnitId,

    [StringLength(100)]
    string? Barcode = null,

    [Range(0, int.MaxValue)]
    int ReorderLevel = 0
);

public record UpdateMedicineRequest(
    [Required]
    [StringLength(200, MinimumLength = 2)]
    string Name,

    [Required]
    [StringLength(50, MinimumLength = 2)]
    string Sku,

    [Range(1, int.MaxValue)]
    int CategoryId,

    [Range(1, int.MaxValue)]
    int GenericNameId,

    [Range(1, int.MaxValue)]
    int ManufacturerId,

    [Range(1, int.MaxValue)]
    int UnitId,

    [StringLength(100)]
    string? Barcode = null,

    [Range(0, int.MaxValue)]
    int ReorderLevel = 0,

    bool IsActive = true
);

public sealed class MedicineQueryParameters : PaginationQueryParameters
{
    public int? CategoryId { get; set; }

    public int? GenericNameId { get; set; }

    public int? ManufacturerId { get; set; }

    public bool? IsActive { get; set; }

    public string? Search { get; set; }
}

public record MedicineResponse(
    int Id,
    string Name,
    string Sku,
    string? Barcode,
    int CategoryId,
    string Category,
    int GenericNameId,
    string GenericName,
    int ManufacturerId,
    string Manufacturer,
    int UnitId,
    string Unit,
    string UnitAbbreviation,
    int ReorderLevel,
    int AvailableStock,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record MedicineSummaryResponse(
    int Id,
    string Name,
    string Sku,
    string? Barcode,
    string Category,
    string GenericName,
    string Manufacturer,
    string Unit,
    int ReorderLevel,
    int AvailableStock,
    bool IsActive
);

public record MedicineBatchSummaryDto(
    int BatchId,
    string BatchNumber,
    DateOnly ManufacturingDate,
    DateOnly ExpiryDate,
    decimal PurchasePrice,
    decimal SellingPrice,
    int AvailableQuantity,
    bool IsExpired
);

public record MedicineStockDetailsResponse(
    int MedicineId,
    string MedicineName,
    string Sku,
    int ReorderLevel,
    int TotalSellableStock,
    int ExpiredStock,
    bool IsLowStock,
    IReadOnlyList<MedicineBatchSummaryDto> Batches
);
