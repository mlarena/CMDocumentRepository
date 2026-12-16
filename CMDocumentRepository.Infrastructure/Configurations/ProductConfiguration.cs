using CMDocumentRepository.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CMDocumentRepository.Infrastructure.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).HasMaxLength(300).IsRequired();
        builder.Property(p => p.Designation).HasMaxLength(100);
        builder.Property(p => p.EquipmentType).HasMaxLength(200);
        builder.Property(p => p.VersionNumberType).HasMaxLength(100);
        builder.Property(p => p.Appearance).HasMaxLength(4000);
        builder.Property(p => p.ImagePath).HasMaxLength(500);
        builder.Property(p => p.Description).HasMaxLength(2000);

        builder.HasIndex(p => p.OrganizationId);
        builder.HasIndex(p => p.Name);

        builder.HasOne(p => p.Organization)
            .WithMany(o => o.Products)
            .HasForeignKey(p => p.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
