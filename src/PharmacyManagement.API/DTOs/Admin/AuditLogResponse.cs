namespace PharmacyManagement.API.DTOs.Admin;

public record AuditLogResponse(
    long Id,
    string? UserId,
    string? UserEmail,
    string Action,
    string EntityName,
    string EntityId,
    string? Details,
    string? IpAddress,
    DateTime CreatedAt
);
