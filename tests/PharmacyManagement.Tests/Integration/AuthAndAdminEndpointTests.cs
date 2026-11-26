using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Admin;
using PharmacyManagement.API.DTOs.Auth;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.Helpers;

namespace PharmacyManagement.Tests.Integration;

public sealed class AuthAndAdminEndpointTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task Register_IgnoresMassAssignedAdminRole_AssignsCashierAndRejectsDuplicateEmail()
    {
        using var client = factory.CreateCookieClient();
        var email = $"cashier.{Guid.NewGuid():N}@pharmacy.local";

        using var payload = new StringContent(
            JsonSerializer.Serialize(new
            {
                fullName = "New Counter Cashier",
                email,
                password = "Password123!",
                confirmPassword = "Password123!",
                role = "Admin"
            }),
            Encoding.UTF8,
            "application/json");

        var registerRes = await client.PostAsync("/api/auth/register", payload);
        Assert.Equal(HttpStatusCode.Created, registerRes.StatusCode);

        var registered = await registerRes.Content.ReadFromJsonAsync<RegisterResponse>(CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(registered);
        Assert.Equal(RoleNames.Cashier, registered.User.Role);

        var dupRes = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Duplicate Cashier", email, "Password123!", "Password123!"));
        Assert.Equal(HttpStatusCode.Conflict, dupRes.StatusCode);
    }

    [Fact]
    public async Task Login_DeactivatedAccount_VerifiesPasswordBeforeReturning403()
    {
        using var adminClient = factory.CreateCookieClient();
        await CustomWebApplicationFactory.LoginAsync(
            adminClient,
            CustomWebApplicationFactory.SeedAdminEmail,
            CustomWebApplicationFactory.SeedAdminPassword);

        using var userClient = factory.CreateCookieClient();
        var email = $"inactive.{Guid.NewGuid():N}@pharmacy.local";
        var (auth, _, _) = await CustomWebApplicationFactory.RegisterAndLoginAsync(userClient, "Inactive User", email);

        var deactivateRes = await adminClient.PatchAsJsonAsync(
            $"/api/admin/users/{auth.User.Id}/status",
            new UpdateUserStatusRequest(false));
        Assert.Equal(HttpStatusCode.NoContent, deactivateRes.StatusCode);

        // Wrong password on an inactive account must still return generic 401 (anti-enumeration).
        using var anonClient = factory.CreateCookieClient();
        var wrongPwRes = await anonClient.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "WrongPassword123!"));
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPwRes.StatusCode);

        // Correct password on an inactive account returns 403 Forbidden.
        var rightPwRes = await anonClient.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Password123!"));
        Assert.Equal(HttpStatusCode.Forbidden, rightPwRes.StatusCode);
    }

    [Fact]
    public async Task Refresh_RequiresCsrfAndRevokesEntireFamilyOnTokenReplay()
    {
        using var client = factory.CreateCookieClient(handleCookies: false);
        var email = $"refresh.{Guid.NewGuid():N}@pharmacy.local";
        var (_, refresh1, csrf1) = await CustomWebApplicationFactory.RegisterAndLoginAsync(client, "Refresh Tester", email);

        // Missing CSRF header -> 403 Forbidden
        using var missingCsrfReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        missingCsrfReq.Headers.Add("Cookie", $"refreshToken={refresh1}; XSRF-TOKEN={csrf1}");
        var missingCsrfRes = await client.SendAsync(missingCsrfReq);
        Assert.Equal(HttpStatusCode.Forbidden, missingCsrfRes.StatusCode);

        // Valid rotation -> 200 OK with rotated cookies
        using var validReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        validReq.Headers.Add("Cookie", $"refreshToken={refresh1}; XSRF-TOKEN={csrf1}");
        validReq.Headers.Add("X-XSRF-TOKEN", csrf1);
        var rotateRes = await client.SendAsync(validReq);
        Assert.Equal(HttpStatusCode.OK, rotateRes.StatusCode);

        var refresh2 = CustomWebApplicationFactory.ExtractCookieValue(rotateRes, "refreshToken")!;
        var csrf2 = CustomWebApplicationFactory.ExtractCookieValue(rotateRes, "XSRF-TOKEN")!;
        Assert.NotEqual(refresh1, refresh2);

        // Replaying old refresh1 must fail (401) AND revoke the newly issued refresh2 family!
        using var replayReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        replayReq.Headers.Add("Cookie", $"refreshToken={refresh1}; XSRF-TOKEN={csrf1}");
        replayReq.Headers.Add("X-XSRF-TOKEN", csrf1);
        var replayRes = await client.SendAsync(replayReq);
        Assert.Equal(HttpStatusCode.Unauthorized, replayRes.StatusCode);

        using var afterCompromiseReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        afterCompromiseReq.Headers.Add("Cookie", $"refreshToken={refresh2}; XSRF-TOKEN={csrf2}");
        afterCompromiseReq.Headers.Add("X-XSRF-TOKEN", csrf2);
        var afterCompromiseRes = await client.SendAsync(afterCompromiseReq);
        Assert.Equal(HttpStatusCode.Unauthorized, afterCompromiseRes.StatusCode);
    }

    [Fact]
    public async Task Admin_ChangeRole_RotatesSecurityStampAndRejectsStaleAccessToken()
    {
        using var adminClient = factory.CreateCookieClient();
        var (adminAuth, _, _) = await CustomWebApplicationFactory.LoginAsync(
            adminClient,
            CustomWebApplicationFactory.SeedAdminEmail,
            CustomWebApplicationFactory.SeedAdminPassword);

        // Self-lockout guard check (Admin cannot change own role)
        var selfRoleRes = await adminClient.PutAsJsonAsync(
            $"/api/admin/users/{adminAuth.User.Id}/role",
            new ChangeUserRoleRequest(RoleNames.Cashier));
        Assert.Equal(HttpStatusCode.BadRequest, selfRoleRes.StatusCode);

        using var userClient = factory.CreateCookieClient();
        var email = $"promote.{Guid.NewGuid():N}@pharmacy.local";
        var (userAuth, _, _) = await CustomWebApplicationFactory.RegisterAndLoginAsync(userClient, "Future Manager", email);

        var meBefore = await userClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meBefore.StatusCode);

        var promoteRes = await adminClient.PutAsJsonAsync(
            $"/api/admin/users/{userAuth.User.Id}/role",
            new ChangeUserRoleRequest(RoleNames.Manager));
        Assert.Equal(HttpStatusCode.NoContent, promoteRes.StatusCode);

        // Stale access token with old SecurityStamp is rejected immediately by OnTokenValidated.
        var meAfter = await userClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meAfter.StatusCode);

        // Re-login reflects updated Manager role and audit log records the change.
        var (newAuth, _, _) = await CustomWebApplicationFactory.LoginAsync(userClient, email, "Password123!");
        Assert.Equal(RoleNames.Manager, newAuth.User.Role);

        var auditRes = await adminClient.GetFromJsonAsync<PagedResponse<AuditLogResponse>>(
            "/api/admin/audit-logs?action=UserRoleChanged",
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(auditRes);
        Assert.Contains(auditRes.Items, a => a.EntityId == userAuth.User.Id);
    }

    [Fact]
    public async Task AuthEndpoints_ExceedingRateLimit_Return429ProblemDetails()
    {
        await using var limitedFactory = new CustomWebApplicationFactory(authPermitLimit: 3);
        await limitedFactory.InitializeAsync();
        using var client = limitedFactory.CreateCookieClient();

        for (var i = 0; i < 3; i++)
        {
            var attempt = await client.PostAsJsonAsync(
                "/api/auth/login",
                new LoginRequest("nobody@pharmacy.local", "WrongPassword123!"));
            Assert.Equal(HttpStatusCode.Unauthorized, attempt.StatusCode);
        }

        var throttled = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("nobody@pharmacy.local", "WrongPassword123!"));
        Assert.Equal(HttpStatusCode.TooManyRequests, throttled.StatusCode);

        var problem = await throttled.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(429, problem.Status);
    }
}
