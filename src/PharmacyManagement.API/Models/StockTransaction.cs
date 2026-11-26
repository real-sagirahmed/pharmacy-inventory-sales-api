using PharmacyManagement.API.Enums;

namespace PharmacyManagement.API.Models;

public class StockTransaction
{
    public long Id { get; set; }

    public int MedicineId { get; set; }

    public int BatchId { get; set; }

    public StockTransactionType TransactionType { get; set; }

    public int QuantityIn { get; set; }

    public int QuantityOut { get; set; }

    public int BalanceAfter { get; set; }

    public string ReferenceType { get; set; } = string.Empty;

    public int ReferenceId { get; set; }

    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public Medicine Medicine { get; set; } = null!;

    public Batch Batch { get; set; } = null!;

    public ApplicationUser CreatedByUser { get; set; } = null!;
}
