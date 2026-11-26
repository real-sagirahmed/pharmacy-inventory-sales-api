using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Configurations;

public class MedicineConfiguration : IEntityTypeConfiguration<Medicine>
{
    public void Configure(EntityTypeBuilder<Medicine> builder)
    {
        builder.ToTable("Medicines", t =>
        {
            t.HasCheckConstraint("CK_Medicines_ReorderLevel_NonNegative", "ReorderLevel >= 0");
        });

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(m => m.Sku)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(m => m.Barcode)
            .HasMaxLength(100);

        builder.Property(m => m.ReorderLevel)
            .IsRequired();

        builder.Property(m => m.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(m => m.CreatedAt)
            .IsRequired();

        builder.HasIndex(m => m.Sku)
            .IsUnique()
            .HasDatabaseName("IX_Medicines_Sku");

        builder.HasIndex(m => m.Barcode)
            .IsUnique()
            .HasFilter("Barcode IS NOT NULL")
            .HasDatabaseName("IX_Medicines_Barcode");

        builder.HasIndex(m => m.Name)
            .HasDatabaseName("IX_Medicines_Name");

        builder.HasOne(m => m.Category)
            .WithMany(c => c.Medicines)
            .HasForeignKey(m => m.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.GenericName)
            .WithMany(g => g.Medicines)
            .HasForeignKey(m => m.GenericNameId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Manufacturer)
            .WithMany(mf => mf.Medicines)
            .HasForeignKey(m => m.ManufacturerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Unit)
            .WithMany(u => u.Medicines)
            .HasForeignKey(m => m.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
