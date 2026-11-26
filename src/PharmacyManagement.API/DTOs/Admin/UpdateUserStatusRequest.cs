using System.ComponentModel.DataAnnotations;

namespace PharmacyManagement.API.DTOs.Admin;

public record UpdateUserStatusRequest(
    [Required]
    bool? IsActive
);
