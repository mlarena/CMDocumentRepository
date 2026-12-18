using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Application.Services;
using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Interfaces;

namespace CMDocumentRepository.Application.Queries;

/// <summary>
/// Batch-заполнение колонки «Доступы» в списках документов
/// (пользователи с выданными правами) без N+1 запросов.
/// Учитывает наследование прав от папки.
/// </summary>
public static class DocumentPermissionFiller
{
    public static async Task FillAsync(
        IEnumerable<DocumentDto> documents,
        IDocumentPermissionRepository permissionRepository,
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository,
        IUserRepository userRepository)
    {
        var docs = documents.ToList();
        if (docs.Count == 0) return;

        var users = (await userRepository.GetAllAsync()).ToDictionary(u => u.Id);
        var ownPermissions = (await permissionRepository.GetByDocumentIdsAsync(docs.Select(d => d.Id))).ToList();

        // Для документов, наследующих права папки, загружаем дерево папок и права папок
        var inheritingDocs = docs.Where(d => d.InheritPermissions && d.FolderId.HasValue).ToList();
        var foldersById = new Dictionary<Guid, Folder>();
        var parentByFolder = new Dictionary<Guid, Guid?>();
        var permissionsByFolder = new Dictionary<Guid, List<FolderPermission>>();

        if (inheritingDocs.Count > 0)
        {
            foldersById = (await folderRepository.GetAllAsync()).ToDictionary(f => f.Id);
            parentByFolder = foldersById.ToDictionary(kv => kv.Key, kv => kv.Value.ParentId);

            var neededFolderIds = new HashSet<Guid>();
            foreach (var doc in inheritingDocs)
            {
                foreach (var id in PermissionInheritance.GetChain(doc.FolderId!.Value, parentByFolder))
                    neededFolderIds.Add(id);
            }

            if (neededFolderIds.Count > 0)
            {
                var folderPermissions = await folderPermissionRepository.GetByFolderIdsAsync(neededFolderIds);
                permissionsByFolder = folderPermissions
                    .GroupBy(p => p.FolderId)
                    .ToDictionary(g => g.Key, g => g.ToList());
            }
        }

        foreach (var doc in docs)
        {
            if (doc.InheritPermissions && doc.FolderId.HasValue)
            {
                var effective = PermissionInheritance.ResolveForFolder(
                    doc.FolderId.Value, parentByFolder, permissionsByFolder);

                doc.Permissions = effective
                    .Select(kv => new DocumentPermissionDto
                    {
                        Id = Guid.Empty,
                        DocumentId = doc.Id,
                        UserId = kv.Key,
                        UserName = GetUserName(users, kv.Key),
                        CanRead = kv.Value.CanRead,
                        CanEdit = kv.Value.CanEdit,
                        CanApprove = kv.Value.CanApprove,
                        CanDelete = kv.Value.CanDelete,
                        IsInherited = true,
                        SourceFolderId = kv.Value.SourceFolderId,
                        SourceFolderName = foldersById.TryGetValue(kv.Value.SourceFolderId, out var source)
                            ? source.Name : null
                    })
                    .ToList();
            }
            else
            {
                doc.Permissions = ownPermissions
                    .Where(p => p.DocumentId == doc.Id)
                    .Select(p => new DocumentPermissionDto
                    {
                        Id = p.Id,
                        DocumentId = p.DocumentId,
                        UserId = p.UserId,
                        UserName = GetUserName(users, p.UserId),
                        CanRead = p.CanRead,
                        CanEdit = p.CanEdit,
                        CanApprove = p.CanApprove,
                        CanDelete = p.CanDelete,
                        IsInherited = false
                    })
                    .ToList();
            }
        }
    }

    internal static string GetUserName(Dictionary<Guid, User> users, Guid userId)
    {
        return users.TryGetValue(userId, out var u)
            ? $"{u.LastName} {u.FirstName}".Trim()
            : "—";
    }
}
