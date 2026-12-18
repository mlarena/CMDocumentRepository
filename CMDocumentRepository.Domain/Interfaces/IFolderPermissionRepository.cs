using CMDocumentRepository.Domain.Entities;

namespace CMDocumentRepository.Domain.Interfaces;

public interface IFolderPermissionRepository : IRepository<FolderPermission>
{
    Task<IEnumerable<FolderPermission>> GetByFolderIdAsync(Guid folderId);
    Task<IEnumerable<FolderPermission>> GetByFolderIdsAsync(IEnumerable<Guid> folderIds);
    Task<IEnumerable<FolderPermission>> GetByUserIdAsync(Guid userId);
    Task<FolderPermission?> GetByFolderAndUserAsync(Guid folderId, Guid userId);
}
