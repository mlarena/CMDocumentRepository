using CMDocumentRepository.Domain.Common;

namespace CMDocumentRepository.Domain.Entities;

/// <summary>
/// Папка (каталог) для организации документов. Поддерживает вложенность (дерево).
/// Документы находятся в папках (Document.FolderId) или в корне (FolderId = null).
/// </summary>
public class Folder : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
    public Guid? OrganizationId { get; set; }

    public Folder? Parent { get; set; }
    public Organization? Organization { get; set; }
    public ICollection<Folder> Children { get; set; } = new List<Folder>();
    public ICollection<Document> Documents { get; set; } = new List<Document>();
    public ICollection<FolderPermission> Permissions { get; set; } = new List<FolderPermission>();
}
