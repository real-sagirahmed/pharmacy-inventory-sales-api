using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Configurations;

public class SaleReturnItemConfiguration : IEntityTypeConfiguration<SaleReturnItem>
{
    public void Configure(EntityTypeBuilder<SaleReturnItem> builder)
    {
        builder.ToTable("SaleReturnItems", t =>
        {
            t.HasCheckConstraint("CK_SaleReturnItems_Quantity_Positive", "Quantity > 0");
            t.HasCheckConstraint("CK_SaleReturnItems_Amounts_NonNegative", "UnitPrice >= 0 AND UnitCost >= 0 AND RefundAmount >= 0");
        });

        builder.HasKey(sri => sri.Id);

        builder.Property(sri => sri.Quantity)
            .IsRequired();

        builder.Property(sri => sri.UnitPrice)
            .HasPrecision(18, 2);

        builder.Property(sri => sri.UnitCost)
            .HasPrecision(18, 4);

        builder.Property(sri => sri.RefundAmount)
            .HasPrecision(18, 2);

        builder.HasIndex(sri => sri.SaleReturnId)
            .HasDatabaseName("IX_SaleReturnItems_SaleReturnId");

        builder.HasOne(sri => sri.SaleReturn)
            .WithMany(sr => sr.Items)
            .HasForeignKey(sri => sri.SaleReturnId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sri => sri.SaleItem)
            .WithMany(si => si.ReturnItems)
            .HasForeignKey(sri => sri.SaleItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sri => sri.Batch)
            .WithMany(b => b.SaleReturnItems)
            .HasForeignKey(sri => sri.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
