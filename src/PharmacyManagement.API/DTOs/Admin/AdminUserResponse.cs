namespace PharmacyManagement.API.DTOs.Admin;

public record AdminUserResponse(
    string Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAt
);
