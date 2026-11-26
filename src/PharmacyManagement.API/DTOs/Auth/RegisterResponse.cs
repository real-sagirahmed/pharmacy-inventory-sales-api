namespace PharmacyManagement.API.DTOs.Auth;

public record RegisterResponse(
    string Message,
    UserSummaryDto User
);
