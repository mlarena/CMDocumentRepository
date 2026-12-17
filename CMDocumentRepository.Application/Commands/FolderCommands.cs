using CMDocumentRepository.Application.DTOs;
using MediatR;

namespace CMDocumentRepository.Application.Commands;

// ========================================
// Папки (каталоги)
// ========================================

public record CreateFolderCommand : IRequest<FolderDto>
{
    public string Name { get; init; } = string.Empty;
    public Guid? ParentId { get; init; }
    public Guid? OrganizationId { get; init; }
}

public record RenameFolderCommand : IRequest<FolderDto>
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
}

public record DeleteFolderCommand : IRequest<bool>
{
    public Guid Id { get; init; }
}

/// <summary>
/// Перемещение документов между папками (или в корень).
/// Версии документов сохраняются: меняется только FolderId.
/// </summary>
public record MoveDocumentsToFolderCommand : IRequest<int>
{
    public List<Guid> DocumentIds { get; init; } = new();
    public Guid? TargetFolderId { get; init; }
}
