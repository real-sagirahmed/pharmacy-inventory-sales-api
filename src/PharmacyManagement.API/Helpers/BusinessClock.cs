using PharmacyManagement.API.Configuration;

namespace PharmacyManagement.API.Helpers;

public static class BusinessClock
{
    public static DateOnly GetBusinessDate(TimeProvider timeProvider, PharmacyOptions options)
    {
        var utcNow = timeProvider.GetUtcNow();
        if (string.Equals(options.BusinessTimeZoneId, "UTC", StringComparison.OrdinalIgnoreCase))
        {
            return DateOnly.FromDateTime(utcNow.UtcDateTime);
        }

        var tz = TimeZoneInfo.FindSystemTimeZoneById(options.BusinessTimeZoneId);
        var localTime = TimeZoneInfo.ConvertTime(utcNow, tz);
        return DateOnly.FromDateTime(localTime.DateTime);
    }

    public static bool IsBatchExpired(DateOnly batchExpiryDate, DateOnly businessDate, bool allowSaleOnExpiryDate)
        => allowSaleOnExpiryDate
            ? batchExpiryDate < businessDate
            : batchExpiryDate <= businessDate;
}
