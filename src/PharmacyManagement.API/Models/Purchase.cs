using PharmacyManagement.API.Enums;

namespace PharmacyManagement.API.Models;

public class Purchase
{
    public int Id { get; set; }

    public string InvoiceNumber { get; set; } = string.Empty;

    public string? GrnNumber { get; set; }

    public int SupplierId { get; set; }

    public string SupplierInvoiceNumber { get; set; } = string.Empty;

    public DateTime PurchaseDate { get; set; }

    public decimal SubTotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal GrandTotal { get; set; }

    public decimal PaidAmount { get; set; }

    public PurchaseStatus Status { get; set; } = PurchaseStatus.Draft;

    public string? Notes { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? ReceivedAt { get; set; }

    public string? ReceivedBy { get; set; }

    public DateTime? CancelledAt { get; set; }

    public string? CancelledBy { get; set; }

    public string? CancellationReason { get; set; }

    public Supplier Supplier { get; set; } = null!;

    public ApplicationUser CreatedByUser { get; set; } = null!;

    public ICollection<PurchaseItem> Items { get; set; } = new List<PurchaseItem>();

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
