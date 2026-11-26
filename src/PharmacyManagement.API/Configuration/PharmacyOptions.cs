using System.ComponentModel.DataAnnotations;

namespace PharmacyManagement.API.Configuration;

public sealed class PharmacyOptions
{
    public const string SectionName = "Pharmacy";

    [Range(0, 50)]
    public decimal DefaultTaxRatePercent { get; set; } = 0m;

    [Range(0, 100)]
    public decimal MaxDiscountPercent { get; set; } = 20m;

    [Range(1, 365)]
    public int NearExpiryThresholdDays { get; set; } = 90;

    // ARCHITECTURAL INTENT: By default expired or expiring-today batches cannot be sold (ExpiryDate > BusinessDate).
    public bool AllowSaleOnExpiryDate { get; set; } = false;

    [Required]
    public string BusinessTimeZoneId { get; set; } = "UTC";
}
