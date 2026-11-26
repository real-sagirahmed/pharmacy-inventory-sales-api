using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Configurations;

public class PurchaseConfiguration : IEntityTypeConfiguration<Purchase>
{
    public void Configure(EntityTypeBuilder<Purchase> builder)
    {
        builder.ToTable("Purchases", t =>
        {
            t.HasCheckConstraint("CK_Purchases_Amounts_NonNegative", "SubTotal >= 0 AND DiscountAmount >= 0 AND TaxAmount >= 0 AND GrandTotal >= 0 AND PaidAmount >= 0");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.InvoiceNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(p => p.GrnNumber)
            .HasMaxLength(50);

        builder.Property(p => p.SupplierInvoiceNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.PurchaseDate)
            .IsRequired();

        builder.Property(p => p.SubTotal)
            .HasPrecision(18, 2);

        builder.Property(p => p.DiscountAmount)
            .HasPrecision(18, 2);

        builder.Property(p => p.TaxAmount)
            .HasPrecision(18, 2);

        builder.Property(p => p.GrandTotal)
            .HasPrecision(18, 2);

        builder.Property(p => p.PaidAmount)
            .HasPrecision(18, 2);

        builder.Property(p => p.Status)
            .IsRequired();

        builder.Property(p => p.Notes)
            .HasMaxLength(500);

        builder.Property(p => p.CreatedBy)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(p => p.CreatedAt)
            .IsRequired();

        builder.Property(p => p.ReceivedBy)
            .HasMaxLength(450);

        builder.Property(p => p.CancelledBy)
            .HasMaxLength(450);

        builder.Property(p => p.CancellationReason)
            .HasMaxLength(300);

        builder.HasIndex(p => p.InvoiceNumber)
            .IsUnique()
            .HasDatabaseName("IX_Purchases_InvoiceNumber");

        builder.HasIndex(p => p.GrnNumber)
            .IsUnique()
            .HasFilter("GrnNumber IS NOT NULL")
            .HasDatabaseName("IX_Purchases_GrnNumber");

        builder.HasIndex(p => new { p.SupplierId, p.PurchaseDate })
            .HasDatabaseName("IX_Purchases_SupplierId_PurchaseDate");

        builder.HasOne(p => p.Supplier)
            .WithMany(s => s.Purchases)
            .HasForeignKey(p => p.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.CreatedByUser)
            .WithMany()
            .HasForeignKey(p => p.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
