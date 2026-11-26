namespace PharmacyManagement.API.Models;

public class SaleItemBatchAllocation
{
    public int Id { get; set; }

    public int SaleItemId { get; set; }

    public int BatchId { get; set; }

    public int Quantity { get; set; }

    public int ReturnedQuantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal UnitCost { get; set; }

    public SaleItem SaleItem { get; set; } = null!;

    public Batch Batch { get; set; } = null!;
}
