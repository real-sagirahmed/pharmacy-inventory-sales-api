namespace PharmacyManagement.API.Models;

public class SaleReturnItem
{
    public int Id { get; set; }

    public int SaleReturnId { get; set; }

    public int SaleItemId { get; set; }

    public int BatchId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal UnitCost { get; set; }

    public decimal RefundAmount { get; set; }

    public SaleReturn SaleReturn { get; set; } = null!;

    public SaleItem SaleItem { get; set; } = null!;

    public Batch Batch { get; set; } = null!;
}
