using PharmacyManagement.API.DTOs.Common;

namespace PharmacyManagement.API.DTOs.Admin;

public sealed class AuditLogQueryParameters : PaginationQueryParameters
{
    public string? EntityName { get; set; }

    public string? Action { get; set; }

    public string? UserId { get; set; }
}
