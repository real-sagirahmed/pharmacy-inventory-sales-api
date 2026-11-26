using System.ComponentModel.DataAnnotations;

namespace PharmacyManagement.API.DTOs.MasterData;

public record CreateCategoryRequest(
    [Required]
    [StringLength(100, MinimumLength = 2)]
    string Name,

    [StringLength(300)]
    string? Description
);

public record UpdateCategoryRequest(
    [Required]
    [StringLength(100, MinimumLength = 2)]
    string Name,

    [StringLength(300)]
    string? Description,

    bool IsActive = true
);

public record CategoryResponse(
    int Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreatedAt
);
