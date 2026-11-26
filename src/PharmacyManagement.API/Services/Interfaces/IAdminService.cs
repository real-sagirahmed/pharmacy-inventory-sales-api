using PharmacyManagement.API.DTOs.Admin;
using PharmacyManagement.API.DTOs.Common;

namespace PharmacyManagement.API.Services.Interfaces;

public interface IAdminService
{
    Task<PagedResponse<AdminUserResponse>> GetUsersAsync(
        AdminUserQueryParameters queryParameters,
        CancellationToken cancellationToken);

    Task<AdminUserResponse> GetUserByIdAsync(
        string targetUserId,
        CancellationToken cancellationToken);

    Task ChangeUserRoleAsync(
        string currentAdminId,
        string targetUserId,
        ChangeUserRoleRequest request,
        CancellationToken cancellationToken);

    Task UpdateUserStatusAsync(
        string currentAdminId,
        string targetUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken);

    Task<PagedResponse<AuditLogResponse>> GetAuditLogsAsync(
        AuditLogQueryParameters queryParameters,
        CancellationToken cancellationToken);
}
