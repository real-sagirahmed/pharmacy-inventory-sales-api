using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Configurations;

public class BatchConfiguration : IEntityTypeConfiguration<Batch>
{
    public void Configure(EntityTypeBuilder<Batch> builder)
    {
        builder.ToTable("Batches", t =>
        {
            t.HasCheckConstraint("CK_Batches_InitialQuantity_Positive", "InitialQuantity > 0");
            t.HasCheckConstraint("CK_Batches_AvailableQuantity_NonNegative", "AvailableQuantity >= 0");
            t.HasCheckConstraint("CK_Batches_Prices_NonNegative", "PurchasePrice >= 0 AND SellingPrice >= 0");
            t.HasCheckConstraint("CK_Batches_ExpiryAfterMfg", "ExpiryDate > ManufacturingDate");
        });

        builder.HasKey(b => b.Id);

        builder.Property(b => b.BatchNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(b => b.ManufacturingDate)
            .IsRequired();

        builder.Property(b => b.ExpiryDate)
            .IsRequired();

        builder.Property(b => b.PurchasePrice)
            .HasPrecision(18, 4);

        builder.Property(b => b.SellingPrice)
            .HasPrecision(18, 2);

        builder.Property(b => b.InitialQuantity)
            .IsRequired();

        builder.Property(b => b.AvailableQuantity)
            .IsRequired();

        builder.Property(b => b.CreatedAt)
            .IsRequired();

        builder.Property(b => b.RowVersion)
            .IsRowVersion();

        builder.HasIndex(b => b.PurchaseItemId)
            .IsUnique()
            .HasDatabaseName("IX_Batches_PurchaseItemId");

        // Composite index ordered for FEFO allocation lookups.
        builder.HasIndex(b => new { b.MedicineId, b.ExpiryDate, b.AvailableQuantity, b.Id })
            .HasDatabaseName("IX_Batches_FEFO_Lookup");

        builder.HasIndex(b => b.AvailableQuantity)
            .HasDatabaseName("IX_Batches_AvailableQuantity");

        builder.HasIndex(b => new { b.MedicineId, b.BatchNumber })
            .HasDatabaseName("IX_Batches_MedicineId_BatchNumber");

        builder.HasOne(b => b.Medicine)
            .WithMany(m => m.Batches)
            .HasForeignKey(b => b.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.PurchaseItem)
            .WithOne(pi => pi.Batch)
            .HasForeignKey<Batch>(b => b.PurchaseItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
