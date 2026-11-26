using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.API.Configurations;

public class GenericNameConfiguration : IEntityTypeConfiguration<GenericName>
{
    public void Configure(EntityTypeBuilder<GenericName> builder)
    {
        builder.ToTable("GenericNames");

        builder.HasKey(g => g.Id);

        builder.Property(g => g.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(g => g.Description)
            .HasMaxLength(300);

        builder.Property(g => g.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(g => g.CreatedAt)
            .IsRequired();

        builder.HasIndex(g => g.Name)
            .IsUnique()
            .HasDatabaseName("IX_GenericNames_Name");
    }
}
