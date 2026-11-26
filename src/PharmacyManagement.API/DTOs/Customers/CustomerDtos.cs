using System.ComponentModel.DataAnnotations;
using PharmacyManagement.API.DTOs.Common;

namespace PharmacyManagement.API.DTOs.Customers;

public record CreateCustomerRequest(
    [Required]
    [StringLength(200, MinimumLength = 2)]
    string Name,

    [StringLength(20)]
    string? Phone,

    [EmailAddress]
    [StringLength(150)]
    string? Email,

    [StringLength(500)]
    string? Address
);

public record UpdateCustomerRequest(
    [Required]
    [StringLength(200, MinimumLength = 2)]
    string Name,

    [StringLength(20)]
    string? Phone,

    [EmailAddress]
    [StringLength(150)]
    string? Email,

    [StringLength(500)]
    string? Address,

    bool IsActive = true
);

public sealed class CustomerQueryParameters : PaginationQueryParameters
{
    public bool? IsActive { get; set; }

    public string? Search { get; set; }
}

public record CustomerResponse(
    int Id,
    string Name,
    string? Phone,
    string? Email,
    string? Address,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record CustomerSaleHistoryItemDto(
    int SaleId,
    string InvoiceNumber,
    DateTime SaleDate,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal DueAmount,
    string Status,
    string PaymentStatus
);
