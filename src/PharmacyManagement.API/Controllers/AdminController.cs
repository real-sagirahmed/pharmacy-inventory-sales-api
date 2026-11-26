using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.API.DTOs.Admin;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.Extensions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Controllers;

[ApiController]
[Authorize(Roles = RoleNames.Admin)]
[Route("api/admin")]
[Produces("application/json")]
public sealed class AdminController(IAdminService adminService) : ControllerBase
{
    /// <summary>
    /// Retrieves a paginated list of all registered user accounts (Admin only).
    /// </summary>
    [HttpGet("users")]
    [ProducesResponseType(typeof(PagedResponse<AdminUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<AdminUserResponse>>> GetUsers(
        [FromQuery] AdminUserQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var users = await adminService.GetUsersAsync(queryParameters, cancellationToken);
        return Ok(users);
    }

    /// <summary>
    /// Retrieves a specific user account by identifier (Admin only).
    /// </summary>
    [HttpGet("users/{id}")]
    [ProducesResponseType(typeof(AdminUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminUserResponse>> GetUserById(
        string id,
        CancellationToken cancellationToken)
    {
        var user = await adminService.GetUserByIdAsync(id, cancellationToken);
        return Ok(user);
    }

    /// <summary>
    /// Updates a user's assigned role among Admin, Manager, or Cashier and invalidates active sessions (Admin only).
    /// </summary>
    [HttpPut("users/{id}/role")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeUserRole(
        string id,
        [FromBody] ChangeUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        var currentAdminId = User.GetRequiredUserId();
        await adminService.ChangeUserRoleAsync(currentAdminId, id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Activates or deactivates a user account and revokes active tokens on deactivation (Admin only).
    /// </summary>
    [HttpPatch("users/{id}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserStatus(
        string id,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        var currentAdminId = User.GetRequiredUserId();
        await adminService.UpdateUserStatusAsync(currentAdminId, id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Retrieves a paginated audit trail across administrative and critical inventory operations (Admin only).
    /// </summary>
    [HttpGet("audit-logs")]
    [ProducesResponseType(typeof(PagedResponse<AuditLogResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<AuditLogResponse>>> GetAuditLogs(
        [FromQuery] AuditLogQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var logs = await adminService.GetAuditLogsAsync(queryParameters, cancellationToken);
        return Ok(logs);
    }
}
