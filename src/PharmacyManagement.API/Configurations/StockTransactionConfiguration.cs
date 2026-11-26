using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Configurations;

public class StockTransactionConfiguration : IEntityTypeConfiguration<StockTransaction>
{
    public void Configure(EntityTypeBuilder<StockTransaction> builder)
    {
        builder.ToTable("StockTransactions", t =>
        {
            t.HasCheckConstraint("CK_StockTransactions_Quantities", "QuantityIn >= 0 AND QuantityOut >= 0 AND BalanceAfter >= 0 AND ((QuantityIn > 0 AND QuantityOut = 0) OR (QuantityOut > 0 AND QuantityIn = 0))");
        });

        builder.HasKey(st => st.Id);

        builder.Property(st => st.TransactionType)
            .IsRequired();

        builder.Property(st => st.QuantityIn)
            .IsRequired();

        builder.Property(st => st.QuantityOut)
            .IsRequired();

        builder.Property(st => st.BalanceAfter)
            .IsRequired();

        builder.Property(st => st.ReferenceType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(st => st.ReferenceId)
            .IsRequired();

        builder.Property(st => st.Reason)
            .HasMaxLength(300);

        builder.Property(st => st.CreatedAt)
            .IsRequired();

        builder.Property(st => st.CreatedBy)
            .IsRequired()
            .HasMaxLength(450);

        builder.HasIndex(st => new { st.MedicineId, st.CreatedAt })
            .HasDatabaseName("IX_StockTransactions_MedicineId_CreatedAt");

        builder.HasIndex(st => new { st.BatchId, st.CreatedAt })
            .HasDatabaseName("IX_StockTransactions_BatchId_CreatedAt");

        builder.HasOne(st => st.Medicine)
            .WithMany(m => m.StockTransactions)
            .HasForeignKey(st => st.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(st => st.Batch)
            .WithMany(b => b.StockTransactions)
            .HasForeignKey(st => st.BatchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(st => st.CreatedByUser)
            .WithMany()
            .HasForeignKey(st => st.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
