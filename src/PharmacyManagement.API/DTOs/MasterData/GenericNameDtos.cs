using System.ComponentModel.DataAnnotations;

namespace PharmacyManagement.API.DTOs.MasterData;

public record CreateGenericNameRequest(
    [Required]
    [StringLength(150, MinimumLength = 2)]
    string Name,

    [StringLength(300)]
    string? Description
);

public record UpdateGenericNameRequest(
    [Required]
    [StringLength(150, MinimumLength = 2)]
    string Name,

    [StringLength(300)]
    string? Description,

    bool IsActive = true
);

public record GenericNameResponse(
    int Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreatedAt
);
