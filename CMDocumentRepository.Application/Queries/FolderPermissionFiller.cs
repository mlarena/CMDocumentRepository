using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Application.Services;
using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Interfaces;

namespace CMDocumentRepository.Application.Queries;

/// <summary>
/// Заполнение эффективных прав доступа к папкам в дереве проводника
/// (с учётом наследования от родительских папок).
/// </summary>
public static class FolderPermissionFiller
{
    public static async Task FillAsync(
        IEnumerable<ExplorerNodeDto> nodes,
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository,
        IUserRepository userRepository)
    {
        var allNodes = Flatten(nodes).ToList();
        if (allNodes.Count == 0) return;

        var users = (await userRepository.GetAllAsync()).ToDictionary(u => u.Id);
        var foldersById = (await folderRepository.GetAllAsync()).ToDictionary(f => f.Id);
        var parentByFolder = foldersById.ToDictionary(kv => kv.Key, kv => kv.Value.ParentId);

        var folderPermissions = (await folderPermissionRepository.GetByFolderIdsAsync(allNodes.Select(n => n.Id))).ToList();
        var permissionsByFolder = folderPermissions
            .GroupBy(p => p.FolderId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var node in allNodes)
        {
            var effective = PermissionInheritance.ResolveForFolder(node.Id, parentByFolder, permissionsByFolder);
            node.Permissions = effective
                .Select(kv => new DocumentPermissionDto
                {
                    Id = Guid.Empty,
                    UserId = kv.Key,
                    UserName = DocumentPermissionFiller.GetUserName(users, kv.Key),
                    CanRead = kv.Value.CanRead,
                    CanEdit = kv.Value.CanEdit,
                    CanApprove = kv.Value.CanApprove,
                    CanDelete = kv.Value.CanDelete,
                    IsInherited = kv.Value.SourceFolderId != node.Id,
                    SourceFolderId = kv.Value.SourceFolderId,
                    SourceFolderName = foldersById.TryGetValue(kv.Value.SourceFolderId, out var source)
                        ? source.Name : null
                })
                .ToList();
        }
    }

    private static IEnumerable<ExplorerNodeDto> Flatten(IEnumerable<ExplorerNodeDto> nodes)
    {
        foreach (var node in nodes)
        {
            yield return node;
            foreach (var child in Flatten(node.Children))
                yield return child;
        }
    }
}
