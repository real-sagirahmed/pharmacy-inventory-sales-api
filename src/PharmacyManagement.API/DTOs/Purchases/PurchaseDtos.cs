using System.ComponentModel.DataAnnotations;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.Enums;

namespace PharmacyManagement.API.DTOs.Purchases;

public record CreatePurchaseItemRequest(
    [Range(1, int.MaxValue)]
    int MedicineId,

    [Required]
    [StringLength(100, MinimumLength = 1)]
    string BatchNumber,

    [Range(1, int.MaxValue)]
    int Quantity,

    [Range(0, int.MaxValue)]
    int FreeQuantity,

    [Range(0, double.MaxValue)]
    decimal UnitCost,

    [Range(0, double.MaxValue)]
    decimal SellingPrice,

    DateOnly ManufacturingDate,

    DateOnly ExpiryDate
) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ExpiryDate <= ManufacturingDate)
        {
            yield return new ValidationResult(
                "ExpiryDate must be after ManufacturingDate.",
                [nameof(ExpiryDate)]);
        }
    }
}

public record CreatePurchaseRequest(
    [Range(1, int.MaxValue)]
    int SupplierId,

    [Required]
    [StringLength(100, MinimumLength = 1)]
    string SupplierInvoiceNumber,

    DateTime PurchaseDate,

    [Range(0, double.MaxValue)]
    decimal DiscountAmount,

    [Range(0, double.MaxValue)]
    decimal TaxAmount,

    [Required]
    [MinLength(1, ErrorMessage = "At least one purchase item is required.")]
    List<CreatePurchaseItemRequest> Items,

    [StringLength(500)]
    string? Notes = null
);

public record ReceivePurchaseRequest(
    DateTime? ReceivedAt = null
);

public record CancelPurchaseRequest(
    [StringLength(300)]
    string? Reason = null
);

public record RecordPurchasePaymentRequest(
    [Required]
    PaymentMethod Method,

    [Range(0.01, double.MaxValue)]
    decimal Amount,

    [StringLength(100)]
    string? ReferenceNumber = null,

    [StringLength(300)]
    string? Notes = null
);

public sealed class PurchaseQueryParameters : PaginationQueryParameters
{
    public int? SupplierId { get; set; }

    public PurchaseStatus? Status { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public string? Search { get; set; }
}

public record PurchaseItemResponse(
    int Id,
    int MedicineId,
    string MedicineName,
    string Sku,
    string BatchNumber,
    int Quantity,
    int FreeQuantity,
    int TotalQuantity,
    decimal UnitCost,
    decimal EffectiveUnitCost,
    decimal SellingPrice,
    decimal LineTotal,
    DateOnly ManufacturingDate,
    DateOnly ExpiryDate,
    int? BatchId
);

public record PurchaseSummaryResponse(
    int Id,
    string InvoiceNumber,
    string? GrnNumber,
    int SupplierId,
    string SupplierName,
    string SupplierInvoiceNumber,
    DateTime PurchaseDate,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    string Status,
    DateTime CreatedAt,
    DateTime? ReceivedAt
);

public record PurchaseDetailResponse(
    int Id,
    string InvoiceNumber,
    string? GrnNumber,
    int SupplierId,
    string SupplierName,
    string SupplierInvoiceNumber,
    DateTime PurchaseDate,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    string Status,
    string? Notes,
    string CreatedBy,
    DateTime CreatedAt,
    DateTime? ReceivedAt,
    string? ReceivedBy,
    DateTime? CancelledAt,
    string? CancellationReason,
    IReadOnlyList<PurchaseItemResponse> Items
);

public record ReceivePurchaseResponse(
    int PurchaseId,
    string InvoiceNumber,
    string GrnNumber,
    string Status,
    int TotalReceivedQuantity,
    DateTime ReceivedAt,
    string Message
);
