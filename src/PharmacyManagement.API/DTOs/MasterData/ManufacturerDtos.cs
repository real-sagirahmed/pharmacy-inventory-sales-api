using System.ComponentModel.DataAnnotations;

namespace PharmacyManagement.API.DTOs.MasterData;

public record CreateManufacturerRequest(
    [Required]
    [StringLength(150, MinimumLength = 2)]
    string Name,

    [StringLength(100)]
    string? Country,

    [StringLength(200)]
    string? ContactInfo
);

public record UpdateManufacturerRequest(
    [Required]
    [StringLength(150, MinimumLength = 2)]
    string Name,

    [StringLength(100)]
    string? Country,

    [StringLength(200)]
    string? ContactInfo,

    bool IsActive = true
);

public record ManufacturerResponse(
    int Id,
    string Name,
    string? Country,
    string? ContactInfo,
    bool IsActive,
    DateTime CreatedAt
);
