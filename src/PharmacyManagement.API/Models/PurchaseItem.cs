namespace PharmacyManagement.API.Models;

public class PurchaseItem
{
    public int Id { get; set; }

    public int PurchaseId { get; set; }

    public int MedicineId { get; set; }

    public string BatchNumber { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public int FreeQuantity { get; set; }

    public decimal UnitCost { get; set; }

    public decimal SellingPrice { get; set; }

    public DateOnly ManufacturingDate { get; set; }

    public DateOnly ExpiryDate { get; set; }

    public Purchase Purchase { get; set; } = null!;

    public Medicine Medicine { get; set; } = null!;

    public Batch? Batch { get; set; }
}
