using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Services.Interfaces;

public record JwtAccessTokenResult(string AccessToken, int ExpiresInSeconds);

public interface IJwtTokenService
{
    JwtAccessTokenResult CreateAccessToken(ApplicationUser user, string role);

    string GenerateRefreshToken();

    string GenerateCsrfToken();

    string HashToken(string rawToken);
}
