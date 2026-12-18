using CMDocumentRepository.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CMDocumentRepository.Infrastructure.Configurations;

public class FolderPermissionConfiguration : IEntityTypeConfiguration<FolderPermission>
{
    public void Configure(EntityTypeBuilder<FolderPermission> builder)
    {
        builder.HasKey(fp => fp.Id);

        builder.HasOne(fp => fp.Folder)
            .WithMany(f => f.Permissions)
            .HasForeignKey(fp => fp.FolderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(fp => fp.User)
            .WithMany()
            .HasForeignKey(fp => fp.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(fp => new { fp.FolderId, fp.UserId }).IsUnique();
    }
}
