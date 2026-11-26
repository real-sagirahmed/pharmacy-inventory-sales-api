using System.ComponentModel.DataAnnotations;
using PharmacyManagement.API.DTOs.Common;

namespace PharmacyManagement.API.DTOs.Suppliers;

public record CreateSupplierRequest(
    [Required]
    [StringLength(200, MinimumLength = 2)]
    string Name,

    [StringLength(150)]
    string? ContactPerson,

    [Required]
    [StringLength(20, MinimumLength = 5)]
    string Phone,

    [EmailAddress]
    [StringLength(150)]
    string? Email,

    [StringLength(500)]
    string? Address
);

public record UpdateSupplierRequest(
    [Required]
    [StringLength(200, MinimumLength = 2)]
    string Name,

    [StringLength(150)]
    string? ContactPerson,

    [Required]
    [StringLength(20, MinimumLength = 5)]
    string Phone,

    [EmailAddress]
    [StringLength(150)]
    string? Email,

    [StringLength(500)]
    string? Address,

    bool IsActive = true
);

public sealed class SupplierQueryParameters : PaginationQueryParameters
{
    public bool? IsActive { get; set; }

    public string? Search { get; set; }
}

public record SupplierResponse(
    int Id,
    string Name,
    string? ContactPerson,
    string Phone,
    string? Email,
    string? Address,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);
