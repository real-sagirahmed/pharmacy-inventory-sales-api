using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PharmacyManagement.API.Configuration;
using PharmacyManagement.API.Models;
using PharmacyManagement.API.Services.Implementations;

namespace PharmacyManagement.Tests.Services;

public sealed class JwtTokenServiceTests
{
    private static JwtTokenService CreateService()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "PharmacyTestIssuer",
            Audience = "PharmacyTestAudience",
            AccessTokenExpirationMinutes = 15,
            RefreshTokenExpirationDays = 7,
            SecretKey = "UnitTest_JwtSigningKey_AtLeast_32Bytes_Long!"
        });

        return new JwtTokenService(options, TimeProvider.System);
    }

    [Fact]
    public void CreateAccessToken_EmbedsExpectedClaimsAndValidatesSignature()
    {
        var service = CreateService();
        var user = new ApplicationUser
        {
            Id = "user-123",
            Email = "cashier@pharmacy.local",
            FullName = "Counter Cashier",
            SecurityStamp = "stamp-abc"
        };

        var result = service.CreateAccessToken(user, "Cashier");

        Assert.Equal(900, result.ExpiresInSeconds);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(
            result.AccessToken,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = "PharmacyTestIssuer",
                ValidateAudience = true,
                ValidAudience = "PharmacyTestAudience",
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes("UnitTest_JwtSigningKey_AtLeast_32Bytes_Long!")),
                ValidateLifetime = true,
                NameClaimType = JwtRegisteredClaimNames.Sub,
                RoleClaimType = "role"
            },
            out _);

        Assert.Equal("user-123", principal.FindFirstValue(JwtRegisteredClaimNames.Sub));
        Assert.Equal("Cashier", principal.FindFirstValue("role"));
        Assert.Equal("stamp-abc", principal.FindFirstValue(JwtTokenService.SecurityStampClaimType));
    }

    [Fact]
    public void HashToken_ReturnsDeterministicLowercaseSha256Hex()
    {
        var service = CreateService();
        var hash1 = service.HashToken("sample-raw-refresh-token");
        var hash2 = service.HashToken("sample-raw-refresh-token");

        Assert.Equal(64, hash1.Length);
        Assert.Equal(hash1, hash2);
        Assert.Equal(hash1.ToLowerInvariant(), hash1);
    }
}
