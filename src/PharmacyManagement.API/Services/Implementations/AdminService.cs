using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Admin;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Models;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Services.Implementations;

public sealed class AdminService(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext,
    IAuditLogService auditLogService,
    TimeProvider timeProvider) : IAdminService
{
    public async Task<PagedResponse<AdminUserResponse>> GetUsersAsync(
        AdminUserQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Users.AsNoTracking();

        if (queryParameters.IsActive.HasValue)
        {
            query = query.Where(u => u.IsActive == queryParameters.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Role))
        {
            var normalizedRole = queryParameters.Role.Trim().ToUpperInvariant();
            query = query.Where(u => dbContext.UserRoles
                .Where(ur => ur.UserId == u.Id)
                .Join(dbContext.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.NormalizedName)
                .Any(rn => rn == normalizedRole));
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                (u.Email != null && u.Email.ToLower().Contains(term)));
        }

        query = query.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            u => new AdminUserResponse(
                u.Id,
                u.FullName,
                u.Email ?? string.Empty,
                dbContext.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(dbContext.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name!)
                    .FirstOrDefault() ?? RoleNames.Cashier,
                u.IsActive,
                u.CreatedAt),
            cancellationToken);
    }

    public async Task<AdminUserResponse> GetUserByIdAsync(
        string targetUserId,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == targetUserId)
            .Select(u => new AdminUserResponse(
                u.Id,
                u.FullName,
                u.Email ?? string.Empty,
                dbContext.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(dbContext.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name!)
                    .FirstOrDefault() ?? RoleNames.Cashier,
                u.IsActive,
                u.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            throw new NotFoundException($"User with ID '{targetUserId}' was not found.");
        }

        return user;
    }

    public async Task ChangeUserRoleAsync(
        string currentAdminId,
        string targetUserId,
        ChangeUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (string.Equals(currentAdminId, targetUserId, StringComparison.Ordinal))
        {
            throw new BadRequestException("Administrators cannot change their own role.");
        }

        var canonicalRole = RoleNames.All.FirstOrDefault(r =>
            string.Equals(r, request.Role.Trim(), StringComparison.OrdinalIgnoreCase));

        if (canonicalRole is null)
        {
            throw new BadRequestException($"Role must be one of: {string.Join(", ", RoleNames.All)}.");
        }

        var targetUser = await userManager.FindByIdAsync(targetUserId);
        if (targetUser is null)
        {
            throw new NotFoundException($"User with ID '{targetUserId}' was not found.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var currentRoles = await userManager.GetRolesAsync(targetUser);
        if (currentRoles.Count > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(targetUser, currentRoles);
            if (!removeResult.Succeeded)
            {
                var errors = string.Join(" ", removeResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to remove existing user roles: {errors}");
            }
        }

        var addResult = await userManager.AddToRoleAsync(targetUser, canonicalRole);
        if (!addResult.Succeeded)
        {
            var errors = string.Join(" ", addResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to assign role '{canonicalRole}': {errors}");
        }

        // Rotate SecurityStamp and revoke active refresh tokens so stale role claims cannot persist.
        await userManager.UpdateSecurityStampAsync(targetUser);
        await RevokeUserRefreshTokensAsync(targetUser.Id, "RoleChanged", cancellationToken);

        await auditLogService.LogAsync(
            currentAdminId,
            "UserRoleChanged",
            "ApplicationUser",
            targetUser.Id,
            $"Role changed from [{string.Join(", ", currentRoles)}] to '{canonicalRole}'.",
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task UpdateUserStatusAsync(
        string currentAdminId,
        string targetUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (string.Equals(currentAdminId, targetUserId, StringComparison.Ordinal))
        {
            throw new BadRequestException("Administrators cannot change their own account active status.");
        }

        var targetUser = await userManager.FindByIdAsync(targetUserId);
        if (targetUser is null)
        {
            throw new NotFoundException($"User with ID '{targetUserId}' was not found.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        targetUser.IsActive = request.IsActive!.Value;
        var updateResult = await userManager.UpdateAsync(targetUser);
        if (!updateResult.Succeeded)
        {
            var errors = string.Join(" ", updateResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to update user status: {errors}");
        }

        if (!targetUser.IsActive)
        {
            await userManager.UpdateSecurityStampAsync(targetUser);
            await RevokeUserRefreshTokensAsync(targetUser.Id, "AccountDeactivated", cancellationToken);
        }

        await auditLogService.LogAsync(
            currentAdminId,
            targetUser.IsActive ? "UserActivated" : "UserDeactivated",
            "ApplicationUser",
            targetUser.Id,
            $"Account IsActive set to {targetUser.IsActive}.",
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<PagedResponse<AuditLogResponse>> GetAuditLogsAsync(
        AuditLogQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(queryParameters.EntityName))
        {
            var entity = queryParameters.EntityName.Trim();
            query = query.Where(a => a.EntityName == entity);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Action))
        {
            var action = queryParameters.Action.Trim();
            query = query.Where(a => a.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.UserId))
        {
            var userId = queryParameters.UserId.Trim();
            query = query.Where(a => a.UserId == userId);
        }

        query = query.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            a => new AuditLogResponse(
                a.Id,
                a.UserId,
                a.User != null ? a.User.Email : null,
                a.Action,
                a.EntityName,
                a.EntityId,
                a.Details,
                a.IpAddress,
                a.CreatedAt),
            cancellationToken);
    }

    private async Task RevokeUserRefreshTokensAsync(
        string userId,
        string reason,
        CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var activeTokens = await dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);

        if (activeTokens.Count == 0)
        {
            return;
        }

        foreach (var token in activeTokens)
        {
            token.RevokedAt = utcNow;
            token.RevokedReason = reason;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
