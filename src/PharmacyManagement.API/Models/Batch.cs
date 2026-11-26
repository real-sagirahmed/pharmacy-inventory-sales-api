namespace PharmacyManagement.API.Models;

public class Batch
{
    public int Id { get; set; }

    public int MedicineId { get; set; }

    public int PurchaseItemId { get; set; }

    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ManufacturingDate { get; set; }

    public DateOnly ExpiryDate { get; set; }

    // Effective unit cost after spreading purchased line cost over Quantity + FreeQuantity.
    public decimal PurchasePrice { get; set; }

    public decimal SellingPrice { get; set; }

    public int InitialQuantity { get; set; }

    public int AvailableQuantity { get; set; }

    public DateTime CreatedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public Medicine Medicine { get; set; } = null!;

    public PurchaseItem PurchaseItem { get; set; } = null!;

    public ICollection<SaleItemBatchAllocation> SaleAllocations { get; set; } = new List<SaleItemBatchAllocation>();

    public ICollection<SaleReturnItem> SaleReturnItems { get; set; } = new List<SaleReturnItem>();

    public ICollection<StockTransaction> StockTransactions { get; set; } = new List<StockTransaction>();
}
