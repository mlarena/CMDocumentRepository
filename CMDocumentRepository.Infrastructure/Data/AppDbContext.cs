using CMDocumentRepository.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CMDocumentRepository.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentVersion> DocumentVersions => Set<DocumentVersion>();
    public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<DocumentPermission> DocumentPermissions => Set<DocumentPermission>();
    public DbSet<Approval> Approvals => Set<Approval>();
    public DbSet<AppTask> Tasks => Set<AppTask>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductCharacteristic> ProductCharacteristics => Set<ProductCharacteristic>();
    public DbSet<ProductDocument> ProductDocuments => Set<ProductDocument>();
    public DbSet<Folder> Folders => Set<Folder>();
    public DbSet<FolderPermission> FolderPermissions => Set<FolderPermission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
