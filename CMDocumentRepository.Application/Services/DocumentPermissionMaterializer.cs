using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Interfaces;

namespace CMDocumentRepository.Application.Services;

/// <summary>
/// Превращение наследуемых прав папки в индивидуальные права документа.
/// Используется при переходе документа на кастомные права.
/// </summary>
public static class DocumentPermissionMaterializer
{
    public static async Task MaterializeAsync(
        Document document,
        IDocumentPermissionRepository documentPermissionRepository,
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository)
    {
        if (!document.InheritPermissions) return;

        var folders = (await folderRepository.GetAllAsync()).ToDictionary(f => f.Id);
        var parentByFolder = folders.ToDictionary(kv => kv.Key, kv => kv.Value.ParentId);

        var chain = document.FolderId.HasValue
            ? PermissionInheritance.GetChain(document.FolderId.Value, parentByFolder)
            : new List<Guid>();

        var permissionsByFolder = new Dictionary<Guid, List<FolderPermission>>();
        if (chain.Count > 0)
        {
            var folderPermissions = await folderPermissionRepository.GetByFolderIdsAsync(chain);
            permissionsByFolder = folderPermissions
                .GroupBy(p => p.FolderId)
                .ToDictionary(g => g.Key, g => g.ToList());
        }

        var effective = document.FolderId.HasValue
            ? PermissionInheritance.ResolveForFolder(document.FolderId.Value, parentByFolder, permissionsByFolder)
            : new Dictionary<Guid, EffectiveFolderPermission>();

        var existing = (await documentPermissionRepository.GetByDocumentIdAsync(document.Id)).ToList();

        foreach (var kv in effective)
        {
            var existingPermission = existing.FirstOrDefault(p => p.UserId == kv.Key);
            if (existingPermission != null)
            {
                existingPermission.CanRead = kv.Value.CanRead;
                existingPermission.CanEdit = kv.Value.CanEdit;
                existingPermission.CanApprove = kv.Value.CanApprove;
                existingPermission.CanDelete = kv.Value.CanDelete;
                await documentPermissionRepository.UpdateAsync(existingPermission);
            }
            else
            {
                await documentPermissionRepository.AddAsync(new DocumentPermission
                {
                    Id = Guid.NewGuid(),
                    DocumentId = document.Id,
                    UserId = kv.Key,
                    CanRead = kv.Value.CanRead,
                    CanEdit = kv.Value.CanEdit,
                    CanApprove = kv.Value.CanApprove,
                    CanDelete = kv.Value.CanDelete,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        document.InheritPermissions = false;
    }
}
