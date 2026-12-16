using CMDocumentRepository.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CMDocumentRepository.Infrastructure.Configurations;

public class ProductDocumentConfiguration : IEntityTypeConfiguration<ProductDocument>
{
    public void Configure(EntityTypeBuilder<ProductDocument> builder)
    {
        builder.HasKey(pd => pd.Id);
        builder.Property(pd => pd.DocumentKind).HasMaxLength(100).IsRequired();
        builder.Property(pd => pd.Note).HasMaxLength(500);

        builder.HasIndex(pd => pd.ProductId);
        builder.HasIndex(pd => new { pd.ProductId, pd.DocumentId }).IsUnique();

        builder.HasOne(pd => pd.Product)
            .WithMany(p => p.Documents)
            .HasForeignKey(pd => pd.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(pd => pd.Document)
            .WithMany()
            .HasForeignKey(pd => pd.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
