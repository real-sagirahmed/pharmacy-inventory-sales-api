using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Services.Implementations;

namespace PharmacyManagement.Tests.Services;

public sealed class FefoBatchAllocatorTests
{
    [Fact]
    public void Allocate_SelectsEarliestExpiryFirst_AndSplitsAcrossBatches()
    {
        var businessDate = new DateOnly(2026, 11, 26);
        var batches = new[]
        {
            new FefoCandidateBatch(1, "BATCH-A", new DateOnly(2027, 6, 30), 50, 8.00m, 12.00m),
            new FefoCandidateBatch(2, "BATCH-B", new DateOnly(2027, 3, 31), 30, 8.50m, 12.50m),
            new FefoCandidateBatch(3, "BATCH-C", new DateOnly(2027, 12, 31), 40, 7.50m, 11.50m)
        };

        var allocations = FefoBatchAllocator.Allocate(
            "Paracetamol 500mg",
            45,
            batches,
            businessDate,
            allowSaleOnExpiryDate: false);

        Assert.Equal(2, allocations.Count);
        Assert.Equal("BATCH-B", allocations[0].BatchNumber);
        Assert.Equal(30, allocations[0].Quantity);
        Assert.Equal(0, allocations[0].RemainingInBatchAfter);

        Assert.Equal("BATCH-A", allocations[1].BatchNumber);
        Assert.Equal(15, allocations[1].Quantity);
        Assert.Equal(35, allocations[1].RemainingInBatchAfter);
    }

    [Fact]
    public void Allocate_TieBreaksIdenticalExpiryByBatchIdAscending()
    {
        var businessDate = new DateOnly(2026, 11, 26);
        var sameExpiry = new DateOnly(2027, 5, 1);
        var batches = new[]
        {
            new FefoCandidateBatch(20, "BATCH-LATER-ID", sameExpiry, 10, 5.00m, 8.00m),
            new FefoCandidateBatch(10, "BATCH-EARLIER-ID", sameExpiry, 10, 5.00m, 8.00m)
        };

        var allocations = FefoBatchAllocator.Allocate(
            "Amoxicillin",
            6,
            batches,
            businessDate,
            allowSaleOnExpiryDate: false);

        Assert.Single(allocations);
        Assert.Equal(10, allocations[0].BatchId);
        Assert.Equal("BATCH-EARLIER-ID", allocations[0].BatchNumber);
    }

    [Fact]
    public void Allocate_ExcludesExpiredAndExpiringTodayBatches()
    {
        var businessDate = new DateOnly(2026, 11, 26);
        var batches = new[]
        {
            new FefoCandidateBatch(1, "BATCH-EXPIRED", new DateOnly(2026, 11, 25), 100, 5m, 10m),
            new FefoCandidateBatch(2, "BATCH-TODAY", new DateOnly(2026, 11, 26), 100, 5m, 10m),
            new FefoCandidateBatch(3, "BATCH-VALID", new DateOnly(2026, 11, 27), 12, 6m, 11m)
        };

        var allocations = FefoBatchAllocator.Allocate(
            "Vitamin C",
            10,
            batches,
            businessDate,
            allowSaleOnExpiryDate: false);

        Assert.Single(allocations);
        Assert.Equal("BATCH-VALID", allocations[0].BatchNumber);
        Assert.Equal(10, allocations[0].Quantity);
    }

    [Fact]
    public void Allocate_WhenOnlyExpiredStockExists_ThrowsUnprocessableEntityException()
    {
        var businessDate = new DateOnly(2026, 11, 26);
        var batches = new[]
        {
            new FefoCandidateBatch(1, "BATCH-EXP", new DateOnly(2026, 11, 26), 25, 5m, 10m)
        };

        Assert.Throws<UnprocessableEntityException>(() =>
            FefoBatchAllocator.Allocate("Omeprazole", 5, batches, businessDate, allowSaleOnExpiryDate: false));
    }

    [Fact]
    public void Allocate_WhenInsufficientSellableStock_ThrowsConflictExceptionWithoutPartialAllocation()
    {
        var businessDate = new DateOnly(2026, 11, 26);
        var batches = new[]
        {
            new FefoCandidateBatch(1, "BATCH-A", new DateOnly(2027, 1, 1), 8, 5m, 10m)
        };

        Assert.Throws<ConflictException>(() =>
            FefoBatchAllocator.Allocate("Cefixime", 10, batches, businessDate, allowSaleOnExpiryDate: false));
    }

    [Fact]
    public void CalculateEffectiveUnitCost_DilutesPaidLineCostOverPaidPlusFreeQuantity()
    {
        var effectiveCost = PurchaseService.CalculateEffectiveUnitCost(100, 10, 10.00m);
        Assert.Equal(9.0909m, effectiveCost);
    }

    [Fact]
    public void RoleNames_LockedToThreePharmacyRoles()
    {
        // Automated regression lock for PharmacyRBAC roles (Section 14.1).
        Assert.Equal(3, RoleNames.All.Count);
        Assert.Contains(RoleNames.Admin, RoleNames.All);
        Assert.Contains(RoleNames.Manager, RoleNames.All);
        Assert.Contains(RoleNames.Cashier, RoleNames.All);
    }
}
