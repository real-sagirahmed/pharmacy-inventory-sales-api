using System.ComponentModel.DataAnnotations;

namespace PharmacyManagement.API.DTOs.MasterData;

public record CreateUnitRequest(
    [Required]
    [StringLength(50, MinimumLength = 1)]
    string Name,

    [Required]
    [StringLength(20, MinimumLength = 1)]
    string Abbreviation
);

public record UpdateUnitRequest(
    [Required]
    [StringLength(50, MinimumLength = 1)]
    string Name,

    [Required]
    [StringLength(20, MinimumLength = 1)]
    string Abbreviation,

    bool IsActive = true
);

public record UnitResponse(
    int Id,
    string Name,
    string Abbreviation,
    bool IsActive,
    DateTime CreatedAt
);
