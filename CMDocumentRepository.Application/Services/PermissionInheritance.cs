using CMDocumentRepository.Domain.Entities;

namespace CMDocumentRepository.Application.Services;

/// <summary>Эффективное право пользователя на папку с указанием источника</summary>
public record EffectiveFolderPermission(bool CanRead, bool CanEdit, bool CanApprove, bool CanDelete, Guid SourceFolderId);

/// <summary>
/// Разрешение наследуемых прав: права идут от корня к папке, права подпапки
/// переопределяют права родительской папки для того же пользователя.
/// </summary>
public static class PermissionInheritance
{
    /// <summary>Цепочка идентификаторов папок от корня до указанной папки</summary>
    public static List<Guid> GetChain(Guid folderId, IReadOnlyDictionary<Guid, Guid?> parentByFolder)
    {
        var chain = new List<Guid>();
        var visited = new HashSet<Guid>();
        Guid? current = folderId;
        while (current.HasValue && visited.Add(current.Value))
        {
            chain.Add(current.Value);
            current = parentByFolder.TryGetValue(current.Value, out var parent) ? parent : null;
        }
        chain.Reverse();
        return chain;
    }

    /// <summary>Эффективные права на папку: ближайшее (по цепочке) право пользователя побеждает</summary>
    public static Dictionary<Guid, EffectiveFolderPermission> ResolveForFolder(
        Guid folderId,
        IReadOnlyDictionary<Guid, Guid?> parentByFolder,
        IReadOnlyDictionary<Guid, List<FolderPermission>> permissionsByFolder)
    {
        var result = new Dictionary<Guid, EffectiveFolderPermission>();
        foreach (var id in GetChain(folderId, parentByFolder))
        {
            if (!permissionsByFolder.TryGetValue(id, out var list)) continue;
            foreach (var p in list)
            {
                result[p.UserId] = new EffectiveFolderPermission(
                    p.CanRead, p.CanEdit, p.CanApprove, p.CanDelete, id);
            }
        }
        return result;
    }
}
