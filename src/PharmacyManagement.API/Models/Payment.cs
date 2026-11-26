using PharmacyManagement.API.Enums;

namespace PharmacyManagement.API.Models;

public class Payment
{
    public int Id { get; set; }

    public int? SaleId { get; set; }

    public int? PurchaseId { get; set; }

    public PaymentDirection Direction { get; set; }

    public PaymentMethod Method { get; set; }

    public decimal Amount { get; set; }

    public string? ReferenceNumber { get; set; }

    public string? Notes { get; set; }

    public DateTime PaidAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public Sale? Sale { get; set; }

    public Purchase? Purchase { get; set; }

    public ApplicationUser CreatedByUser { get; set; } = null!;
}
