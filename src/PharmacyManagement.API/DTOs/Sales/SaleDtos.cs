using System.ComponentModel.DataAnnotations;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.Enums;

namespace PharmacyManagement.API.DTOs.Sales;

public record CreateSaleItemRequest(
    [Range(1, int.MaxValue)]
    int MedicineId,

    [Range(1, int.MaxValue)]
    int Quantity
);

public record CreateSalePaymentRequest(
    [Required]
    PaymentMethod Method,

    [Range(0.01, double.MaxValue)]
    decimal Amount,

    [StringLength(100)]
    string? ReferenceNumber = null,

    [StringLength(300)]
    string? Notes = null
);

public record CreateSaleRequest(
    int? CustomerId,

    [Range(0, double.MaxValue)]
    decimal DiscountAmount,

    [Required]
    [MinLength(1, ErrorMessage = "At least one sale item is required.")]
    List<CreateSaleItemRequest> Items,

    List<CreateSalePaymentRequest>? Payments = null,

    [StringLength(100)]
    string? IdempotencyKey = null,

    [StringLength(500)]
    string? Notes = null
);

public record RecordSalePaymentRequest(
    [Required]
    PaymentMethod Method,

    [Range(0.01, double.MaxValue)]
    decimal Amount,

    [StringLength(100)]
    string? ReferenceNumber = null,

    [StringLength(300)]
    string? Notes = null
);

public record CreateSaleReturnItemRequest(
    [Range(1, int.MaxValue)]
    int MedicineId,

    [Range(1, int.MaxValue)]
    int Quantity
);

public record CreateSaleReturnRequest(
    [Required]
    [StringLength(300, MinimumLength = 3)]
    string Reason,

    [Required]
    [MinLength(1, ErrorMessage = "At least one return item is required.")]
    List<CreateSaleReturnItemRequest> Items,

    PaymentMethod? RefundMethod = null
);

public sealed class SaleQueryParameters : PaginationQueryParameters
{
    public int? CustomerId { get; set; }

    public SaleStatus? Status { get; set; }

    public PaymentStatus? PaymentStatus { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public string? Search { get; set; }
}

public record SaleAllocationDto(
    int Id,
    int SaleItemId,
    int MedicineId,
    string MedicineName,
    int BatchId,
    string BatchNumber,
    DateOnly ExpiryDate,
    int Quantity,
    int ReturnedQuantity,
    decimal UnitPrice,
    decimal UnitCost
);

public record SaleItemDto(
    int Id,
    int MedicineId,
    string MedicineName,
    string Sku,
    int Quantity,
    int ReturnedQuantity,
    decimal UnitPrice,
    decimal UnitCost,
    decimal DiscountAmount,
    decimal LineTotal
);

public record SalePaymentDto(
    int Id,
    string Direction,
    string Method,
    decimal Amount,
    string? ReferenceNumber,
    DateTime PaidAt
);

public record SaleSummaryResponse(
    int Id,
    string InvoiceNumber,
    int? CustomerId,
    string? CustomerName,
    DateTime SaleDate,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal DueAmount,
    string Status,
    string PaymentStatus,
    string CreatedBy
);

public record SaleResponse(
    int Id,
    string InvoiceNumber,
    int? CustomerId,
    string? CustomerName,
    DateTime SaleDate,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxRatePercent,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal DueAmount,
    string Status,
    string PaymentStatus,
    string? IdempotencyKey,
    string? Notes,
    string CreatedBy,
    DateTime CreatedAt,
    IReadOnlyList<SaleItemDto> Items,
    IReadOnlyList<SalePaymentDto> Payments
);

public record SaleInvoiceResponse(
    int SaleId,
    string InvoiceNumber,
    DateTime SaleDate,
    string CashierId,
    string CashierName,
    string? CustomerName,
    string? CustomerPhone,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxRatePercent,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal DueAmount,
    string Status,
    string PaymentStatus,
    IReadOnlyList<SaleItemDto> Items,
    IReadOnlyList<SalePaymentDto> Payments
);

public record SaleReturnItemDto(
    int Id,
    int SaleItemId,
    int MedicineId,
    string MedicineName,
    int BatchId,
    string BatchNumber,
    int Quantity,
    decimal UnitPrice,
    decimal UnitCost,
    decimal RefundAmount
);

public record SaleReturnResponse(
    int Id,
    string ReturnNumber,
    int SaleId,
    string SaleInvoiceNumber,
    DateTime ReturnDate,
    string Reason,
    decimal TotalRefundAmount,
    string SaleStatus,
    string PaymentStatus,
    IReadOnlyList<SaleReturnItemDto> Items
);
