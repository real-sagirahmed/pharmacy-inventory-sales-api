using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Configurations;

public class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.ToTable("Sales", t =>
        {
            t.HasCheckConstraint("CK_Sales_Amounts_NonNegative", "SubTotal >= 0 AND DiscountAmount >= 0 AND TaxRatePercent >= 0 AND TaxAmount >= 0 AND GrandTotal >= 0 AND PaidAmount >= 0 AND DueAmount >= 0");
        });

        builder.HasKey(s => s.Id);

        builder.Property(s => s.InvoiceNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(s => s.SaleDate)
            .IsRequired();

        builder.Property(s => s.SubTotal)
            .HasPrecision(18, 2);

        builder.Property(s => s.DiscountAmount)
            .HasPrecision(18, 2);

        builder.Property(s => s.TaxRatePercent)
            .HasPrecision(5, 2);

        builder.Property(s => s.TaxAmount)
            .HasPrecision(18, 2);

        builder.Property(s => s.GrandTotal)
            .HasPrecision(18, 2);

        builder.Property(s => s.PaidAmount)
            .HasPrecision(18, 2);

        builder.Property(s => s.DueAmount)
            .HasPrecision(18, 2);

        builder.Property(s => s.Status)
            .IsRequired();

        builder.Property(s => s.PaymentStatus)
            .IsRequired();

        builder.Property(s => s.IdempotencyKey)
            .HasMaxLength(100);

        builder.Property(s => s.Notes)
            .HasMaxLength(500);

        builder.Property(s => s.CreatedBy)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(s => s.CreatedAt)
            .IsRequired();

        builder.HasIndex(s => s.InvoiceNumber)
            .IsUnique()
            .HasDatabaseName("IX_Sales_InvoiceNumber");

        builder.HasIndex(s => new { s.CreatedBy, s.IdempotencyKey })
            .IsUnique()
            .HasFilter("IdempotencyKey IS NOT NULL")
            .HasDatabaseName("IX_Sales_CreatedBy_IdempotencyKey");

        builder.HasIndex(s => s.SaleDate)
            .HasDatabaseName("IX_Sales_SaleDate");

        builder.HasIndex(s => new { s.CreatedBy, s.SaleDate })
            .HasDatabaseName("IX_Sales_CreatedBy_SaleDate");

        builder.HasOne(s => s.Customer)
            .WithMany(c => c.Sales)
            .HasForeignKey(s => s.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.CreatedByUser)
            .WithMany()
            .HasForeignKey(s => s.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
