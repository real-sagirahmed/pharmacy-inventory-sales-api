using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Configurations;

public class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
{
    public void Configure(EntityTypeBuilder<SaleItem> builder)
    {
        builder.ToTable("SaleItems", t =>
        {
            t.HasCheckConstraint("CK_SaleItems_Quantity_Positive", "Quantity > 0");
            t.HasCheckConstraint("CK_SaleItems_ReturnedQuantity_Range", "ReturnedQuantity >= 0 AND ReturnedQuantity <= Quantity");
            t.HasCheckConstraint("CK_SaleItems_Amounts_NonNegative", "UnitPrice >= 0 AND UnitCost >= 0 AND DiscountAmount >= 0 AND LineTotal >= 0");
        });

        builder.HasKey(si => si.Id);

        builder.Property(si => si.Quantity)
            .IsRequired();

        builder.Property(si => si.ReturnedQuantity)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(si => si.UnitPrice)
            .HasPrecision(18, 2);

        builder.Property(si => si.UnitCost)
            .HasPrecision(18, 4);

        builder.Property(si => si.DiscountAmount)
            .HasPrecision(18, 2);

        builder.Property(si => si.LineTotal)
            .HasPrecision(18, 2);

        builder.HasIndex(si => si.SaleId)
            .HasDatabaseName("IX_SaleItems_SaleId");

        builder.HasIndex(si => si.MedicineId)
            .HasDatabaseName("IX_SaleItems_MedicineId");

        builder.HasOne(si => si.Sale)
            .WithMany(s => s.Items)
            .HasForeignKey(si => si.SaleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(si => si.Medicine)
            .WithMany(m => m.SaleItems)
            .HasForeignKey(si => si.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
