using CMDocumentRepository.Domain.Common;

namespace CMDocumentRepository.Domain.Entities;

/// <summary>
/// Права доступа пользователя к папке. Документы наследуют права папки,
/// если у них не заданы индивидуальные (кастомные) права.
/// </summary>
public class FolderPermission : BaseEntity
{
    public Guid FolderId { get; set; }
    public Guid UserId { get; set; }
    public bool CanRead { get; set; } = true;
    public bool CanEdit { get; set; }
    public bool CanApprove { get; set; }
    public bool CanDelete { get; set; }

    public Folder Folder { get; set; } = null!;
    public User User { get; set; } = null!;
}
