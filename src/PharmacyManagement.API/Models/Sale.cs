using PharmacyManagement.API.Enums;

namespace PharmacyManagement.API.Models;

public class Sale
{
    public int Id { get; set; }

    public string InvoiceNumber { get; set; } = string.Empty;

    public int? CustomerId { get; set; }

    public DateTime SaleDate { get; set; }

    public decimal SubTotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxRatePercent { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal GrandTotal { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal DueAmount { get; set; }

    public SaleStatus Status { get; set; } = SaleStatus.Completed;

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

    public string? IdempotencyKey { get; set; }

    public string? Notes { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public Customer? Customer { get; set; }

    public ApplicationUser CreatedByUser { get; set; } = null!;

    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public ICollection<SaleReturn> Returns { get; set; } = new List<SaleReturn>();
}
