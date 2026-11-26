using System.ComponentModel.DataAnnotations;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.Enums;

namespace PharmacyManagement.API.DTOs.Inventory;

public sealed class StockQueryParameters : PaginationQueryParameters
{
    public int? CategoryId { get; set; }

    public bool LowStockOnly { get; set; }

    public string? Search { get; set; }
}

public sealed class BatchQueryParameters : PaginationQueryParameters
{
    public int? MedicineId { get; set; }

    public bool IncludeDepleted { get; set; }

    public bool ExpiredOnly { get; set; }

    public string? Search { get; set; }
}

public sealed class StockTransactionQueryParameters : PaginationQueryParameters
{
    public int? MedicineId { get; set; }

    public int? BatchId { get; set; }

    public StockTransactionType? TransactionType { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }
}

public record MedicineStockSummaryDto(
    int MedicineId,
    string MedicineName,
    string Sku,
    string Category,
    string Unit,
    int ReorderLevel,
    int AvailableQuantity,
    int ExpiredQuantity,
    int ActiveBatchCount,
    bool IsLowStock
);

public record LowStockItemDto(
    int MedicineId,
    string MedicineName,
    string Sku,
    int AvailableQuantity,
    int ReorderLevel,
    string Status
);

public record LowStockListResponse(
    IReadOnlyList<LowStockItemDto> Items,
    int TotalCount
);

public record NearExpiryItemDto(
    int BatchId,
    int MedicineId,
    string MedicineName,
    string Sku,
    string BatchNumber,
    int AvailableQuantity,
    DateOnly ExpiryDate,
    int DaysRemaining
);

public record NearExpiryListResponse(
    IReadOnlyList<NearExpiryItemDto> Items,
    int TotalCount
);

public record ExpiredBatchItemDto(
    int BatchId,
    int MedicineId,
    string MedicineName,
    string Sku,
    string BatchNumber,
    int AvailableQuantity,
    DateOnly ExpiryDate,
    int DaysExpired,
    decimal EstimatedLossValue
);

public record ExpiredStockListResponse(
    IReadOnlyList<ExpiredBatchItemDto> Items,
    int TotalCount
);

public record BatchSummaryResponse(
    int Id,
    int MedicineId,
    string MedicineName,
    string Sku,
    string BatchNumber,
    DateOnly ManufacturingDate,
    DateOnly ExpiryDate,
    decimal PurchasePrice,
    decimal SellingPrice,
    int InitialQuantity,
    int AvailableQuantity,
    bool IsExpired,
    DateTime CreatedAt
);

public record BatchDetailResponse(
    int Id,
    int MedicineId,
    string MedicineName,
    string Sku,
    int PurchaseItemId,
    string BatchNumber,
    DateOnly ManufacturingDate,
    DateOnly ExpiryDate,
    decimal PurchasePrice,
    decimal SellingPrice,
    int InitialQuantity,
    int AvailableQuantity,
    bool IsExpired,
    DateTime CreatedAt,
    IReadOnlyList<StockTransactionResponse> RecentTransactions
);

public record CreateStockAdjustmentRequest(
    [Range(1, int.MaxValue)]
    int BatchId,

    [Required]
    StockTransactionType TransactionType,

    [Range(1, int.MaxValue)]
    int Quantity,

    [Required]
    [StringLength(300, MinimumLength = 3)]
    string Reason
);

public record StockTransactionResponse(
    long Id,
    int MedicineId,
    string MedicineName,
    int BatchId,
    string BatchNumber,
    string TransactionType,
    int QuantityIn,
    int QuantityOut,
    int BalanceAfter,
    string ReferenceType,
    int ReferenceId,
    string? Reason,
    DateTime CreatedAt,
    string CreatedBy
);
