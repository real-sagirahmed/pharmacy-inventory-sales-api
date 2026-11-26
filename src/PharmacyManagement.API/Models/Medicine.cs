namespace PharmacyManagement.API.Models;

public class Medicine
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int GenericNameId { get; set; }

    public int CategoryId { get; set; }

    public int ManufacturerId { get; set; }

    public int UnitId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string? Barcode { get; set; }

    public int ReorderLevel { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public GenericName GenericName { get; set; } = null!;

    public Category Category { get; set; } = null!;

    public Manufacturer Manufacturer { get; set; } = null!;

    public Unit Unit { get; set; } = null!;

    public ICollection<PurchaseItem> PurchaseItems { get; set; } = new List<PurchaseItem>();

    public ICollection<Batch> Batches { get; set; } = new List<Batch>();

    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();

    public ICollection<StockTransaction> StockTransactions { get; set; } = new List<StockTransaction>();
}
