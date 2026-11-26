using System.ComponentModel.DataAnnotations;

namespace PharmacyManagement.API.DTOs.Admin;

public record ChangeUserRoleRequest(
    [Required]
    string Role
);
