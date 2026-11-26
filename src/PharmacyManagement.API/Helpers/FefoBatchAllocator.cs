using PharmacyManagement.API.Exceptions;

namespace PharmacyManagement.API.Helpers;

public sealed record FefoCandidateBatch(
    int BatchId,
    string BatchNumber,
    DateOnly ExpiryDate,
    int AvailableQuantity,
    decimal PurchasePrice,
    decimal SellingPrice
);

public sealed record FefoAllocationResult(
    int BatchId,
    string BatchNumber,
    int Quantity,
    decimal UnitPrice,
    decimal UnitCost,
    int RemainingInBatchAfter
);

public static class FefoBatchAllocator
{
    public static IReadOnlyList<FefoAllocationResult> Allocate(
        string medicineName,
        int requestedQuantity,
        IEnumerable<FefoCandidateBatch> candidateBatches,
        DateOnly businessDate,
        bool allowSaleOnExpiryDate)
    {
        if (requestedQuantity <= 0)
        {
            throw new BadRequestException("Requested sale quantity must be greater than zero.");
        }

        var batches = candidateBatches.ToList();
        var eligibleBatches = batches
            .Where(b => b.AvailableQuantity > 0
                        && !BusinessClock.IsBatchExpired(b.ExpiryDate, businessDate, allowSaleOnExpiryDate))
            .OrderBy(b => b.ExpiryDate)
            .ThenBy(b => b.BatchId)
            .ToList();

        var totalEligible = eligibleBatches.Sum(b => b.AvailableQuantity);
        if (totalEligible < requestedQuantity)
        {
            var expiredStock = batches
                .Where(b => b.AvailableQuantity > 0
                            && BusinessClock.IsBatchExpired(b.ExpiryDate, businessDate, allowSaleOnExpiryDate))
                .Sum(b => b.AvailableQuantity);

            if (totalEligible == 0 && expiredStock > 0)
            {
                throw new UnprocessableEntityException(
                    $"All available stock ({expiredStock} units) for '{medicineName}' is expired and cannot be sold.");
            }

            throw new ConflictException(
                $"Insufficient sellable stock for '{medicineName}'. Requested: {requestedQuantity}, Available: {totalEligible}.");
        }

        var allocations = new List<FefoAllocationResult>();
        var remaining = requestedQuantity;

        foreach (var batch in eligibleBatches)
        {
            if (remaining == 0)
            {
                break;
            }

            var take = Math.Min(remaining, batch.AvailableQuantity);
            allocations.Add(new FefoAllocationResult(
                batch.BatchId,
                batch.BatchNumber,
                take,
                batch.SellingPrice,
                batch.PurchasePrice,
                batch.AvailableQuantity - take));

            remaining -= take;
        }

        return allocations;
    }
}
