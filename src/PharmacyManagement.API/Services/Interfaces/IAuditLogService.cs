namespace PharmacyManagement.API.Services.Interfaces;

public interface IAuditLogService
{
    Task LogAsync(
        string? userId,
        string action,
        string entityName,
        string entityId,
        string? details = null,
        CancellationToken cancellationToken = default);
}
