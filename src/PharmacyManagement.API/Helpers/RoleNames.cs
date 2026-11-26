namespace PharmacyManagement.API.Helpers;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Cashier = "Cashier";

    public static readonly IReadOnlyList<string> All = [Admin, Manager, Cashier];
}
