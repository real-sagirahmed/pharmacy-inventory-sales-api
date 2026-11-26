using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Configurations;

public class SaleReturnConfiguration : IEntityTypeConfiguration<SaleReturn>
{
    public void Configure(EntityTypeBuilder<SaleReturn> builder)
    {
        builder.ToTable("SaleReturns", t =>
        {
            t.HasCheckConstraint("CK_SaleReturns_RefundAmount_NonNegative", "TotalRefundAmount >= 0");
        });

        builder.HasKey(sr => sr.Id);

        builder.Property(sr => sr.ReturnNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(sr => sr.ReturnDate)
            .IsRequired();

        builder.Property(sr => sr.Reason)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(sr => sr.TotalRefundAmount)
            .HasPrecision(18, 2);

        builder.Property(sr => sr.CreatedBy)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(sr => sr.CreatedAt)
            .IsRequired();

        builder.HasIndex(sr => sr.ReturnNumber)
            .IsUnique()
            .HasDatabaseName("IX_SaleReturns_ReturnNumber");

        builder.HasIndex(sr => sr.SaleId)
            .HasDatabaseName("IX_SaleReturns_SaleId");

        builder.HasOne(sr => sr.Sale)
            .WithMany(s => s.Returns)
            .HasForeignKey(sr => sr.SaleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sr => sr.CreatedByUser)
            .WithMany()
            .HasForeignKey(sr => sr.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
