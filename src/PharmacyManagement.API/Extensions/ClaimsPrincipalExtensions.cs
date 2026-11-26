using System.Security.Claims;
using PharmacyManagement.API.Exceptions;

namespace PharmacyManagement.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string GetRequiredUserId(this ClaimsPrincipal principal)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? principal.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new UnauthorizedException("User identity claim is missing from the authentication token.");
        }

        return userId;
    }

    public static string? GetPrimaryRole(this ClaimsPrincipal principal)
        => principal.FindFirstValue("role") ?? principal.FindFirstValue(ClaimTypes.Role);
}
