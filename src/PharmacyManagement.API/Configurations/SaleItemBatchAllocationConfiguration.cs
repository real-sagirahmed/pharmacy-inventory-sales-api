using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Configurations;

public class SaleItemBatchAllocationConfiguration : IEntityTypeConfiguration<SaleItemBatchAllocation>
{
    public void Configure(EntityTypeBuilder<SaleItemBatchAllocation> builder)
    {
        builder.ToTable("SaleItemBatchAllocations", t =>
        {
            t.HasCheckConstraint("CK_SaleItemBatchAllocations_Quantity_Positive", "Quantity > 0");
            t.HasCheckConstraint("CK_SaleItemBatchAllocations_ReturnedQuantity_Range", "ReturnedQuantity >= 0 AND ReturnedQuantity <= Quantity");
            t.HasCheckConstraint("CK_SaleItemBatchAllocations_Prices_NonNegative", "UnitPrice >= 0 AND UnitCost >= 0");
        });

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Quantity)
            .IsRequired();

        builder.Property(a => a.ReturnedQuantity)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(a => a.UnitPrice)
            .HasPrecision(18, 2);

        builder.Property(a => a.UnitCost)
            .HasPrecision(18, 4);

        builder.HasIndex(a => a.SaleItemId)
            .HasDatabaseName("IX_SaleItemBatchAllocations_SaleItemId");

        builder.HasIndex(a => a.BatchId)
            .HasDatabaseName("IX_SaleItemBatchAllocations_BatchId");

        builder.HasOne(a => a.SaleItem)
            .WithMany(si => si.BatchAllocations)
            .HasForeignKey(a => a.SaleItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Batch)
            .WithMany(b => b.SaleAllocations)
            .HasForeignKey(a => a.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
