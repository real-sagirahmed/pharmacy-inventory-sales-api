namespace PharmacyManagement.API.Models;

public class SaleReturn
{
    public int Id { get; set; }

    public string ReturnNumber { get; set; } = string.Empty;

    public int SaleId { get; set; }

    public DateTime ReturnDate { get; set; }

    public string Reason { get; set; } = string.Empty;

    public decimal TotalRefundAmount { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public Sale Sale { get; set; } = null!;

    public ApplicationUser CreatedByUser { get; set; } = null!;

    public ICollection<SaleReturnItem> Items { get; set; } = new List<SaleReturnItem>();
}
