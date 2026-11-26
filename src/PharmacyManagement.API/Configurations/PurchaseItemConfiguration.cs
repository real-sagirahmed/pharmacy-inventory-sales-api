using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Configurations;

public class PurchaseItemConfiguration : IEntityTypeConfiguration<PurchaseItem>
{
    public void Configure(EntityTypeBuilder<PurchaseItem> builder)
    {
        builder.ToTable("PurchaseItems", t =>
        {
            t.HasCheckConstraint("CK_PurchaseItems_Quantity_Positive", "Quantity > 0");
            t.HasCheckConstraint("CK_PurchaseItems_FreeQuantity_NonNegative", "FreeQuantity >= 0");
            t.HasCheckConstraint("CK_PurchaseItems_Prices_NonNegative", "UnitCost >= 0 AND SellingPrice >= 0");
            t.HasCheckConstraint("CK_PurchaseItems_ExpiryAfterMfg", "ExpiryDate > ManufacturingDate");
        });

        builder.HasKey(pi => pi.Id);

        builder.Property(pi => pi.BatchNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(pi => pi.Quantity)
            .IsRequired();

        builder.Property(pi => pi.FreeQuantity)
            .IsRequired();

        builder.Property(pi => pi.UnitCost)
            .HasPrecision(18, 2);

        builder.Property(pi => pi.SellingPrice)
            .HasPrecision(18, 2);

        builder.Property(pi => pi.ManufacturingDate)
            .IsRequired();

        builder.Property(pi => pi.ExpiryDate)
            .IsRequired();

        builder.HasIndex(pi => pi.PurchaseId)
            .HasDatabaseName("IX_PurchaseItems_PurchaseId");

        builder.HasIndex(pi => pi.MedicineId)
            .HasDatabaseName("IX_PurchaseItems_MedicineId");

        builder.HasOne(pi => pi.Purchase)
            .WithMany(p => p.Items)
            .HasForeignKey(pi => pi.PurchaseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pi => pi.Medicine)
            .WithMany(m => m.PurchaseItems)
            .HasForeignKey(pi => pi.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
