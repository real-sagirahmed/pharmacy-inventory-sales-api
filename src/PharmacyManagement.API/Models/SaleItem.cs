namespace PharmacyManagement.API.Models;

public class SaleItem
{
    public int Id { get; set; }

    public int SaleId { get; set; }

    public int MedicineId { get; set; }

    public int Quantity { get; set; }

    public int ReturnedQuantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal UnitCost { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal LineTotal { get; set; }

    public Sale Sale { get; set; } = null!;

    public Medicine Medicine { get; set; } = null!;

    public ICollection<SaleItemBatchAllocation> BatchAllocations { get; set; } = new List<SaleItemBatchAllocation>();

    public ICollection<SaleReturnItem> ReturnItems { get; set; } = new List<SaleReturnItem>();
}
