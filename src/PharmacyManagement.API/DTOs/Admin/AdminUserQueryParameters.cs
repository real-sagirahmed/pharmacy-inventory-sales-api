using PharmacyManagement.API.DTOs.Common;

namespace PharmacyManagement.API.DTOs.Admin;

public sealed class AdminUserQueryParameters : PaginationQueryParameters
{
    public bool? IsActive { get; set; }

    public string? Role { get; set; }

    public string? Search { get; set; }
}
