using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Interfaces;
using CMDocumentRepository.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CMDocumentRepository.Infrastructure.Repositories;

public class DocumentPermissionRepository : Repository<DocumentPermission>, IDocumentPermissionRepository
{
    public DocumentPermissionRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<DocumentPermission>> GetByDocumentIdAsync(Guid documentId)
    {
        return await _dbSet
            .Where(dp => dp.DocumentId == documentId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<DocumentPermission>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .Where(dp => dp.UserId == userId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<DocumentPermission>> GetByDocumentIdsAsync(IEnumerable<Guid> documentIds)
    {
        var ids = documentIds.ToList();
        return await _dbSet
            .Where(dp => ids.Contains(dp.DocumentId))
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<DocumentPermission?> GetByDocumentAndUserAsync(Guid documentId, Guid userId)
    {
        return await _dbSet
            .FirstOrDefaultAsync(dp => dp.DocumentId == documentId && dp.UserId == userId);
    }

    public async Task<bool> HasPermissionAsync(Guid documentId, Guid userId, string permissionType)
    {
        var doc = await _context.Documents.AsNoTracking()
            .Where(d => d.Id == documentId)
            .Select(d => new { d.FolderId, d.InheritPermissions })
            .FirstOrDefaultAsync();

        if (doc == null) return false;

        // Документ наследует права папки: ищем ближайшую папку в цепочке предков,
        // где пользователю выданы права (права подпапки переопределяют права родительской)
        if (doc.InheritPermissions && doc.FolderId.HasValue)
        {
            Guid? folderId = doc.FolderId;
            var visited = new HashSet<Guid>();
            while (folderId.HasValue && visited.Add(folderId.Value))
            {
                var folderPermission = await _context.FolderPermissions.AsNoTracking()
                    .FirstOrDefaultAsync(fp => fp.FolderId == folderId.Value && fp.UserId == userId);

                if (folderPermission != null)
                {
                    return CheckPermission(permissionType,
                        folderPermission.CanRead, folderPermission.CanEdit,
                        folderPermission.CanApprove, folderPermission.CanDelete);
                }

                folderId = await _context.Folders.AsNoTracking()
                    .Where(f => f.Id == folderId.Value)
                    .Select(f => f.ParentId)
                    .FirstOrDefaultAsync();
            }
            return false;
        }

        // Индивидуальные (кастомные) права документа
        var permission = await _dbSet.AsNoTracking()
            .FirstOrDefaultAsync(dp => dp.DocumentId == documentId && dp.UserId == userId);

        if (permission == null) return false;

        return CheckPermission(permissionType,
            permission.CanRead, permission.CanEdit, permission.CanApprove, permission.CanDelete);
    }

    private static bool CheckPermission(string permissionType, bool canRead, bool canEdit, bool canApprove, bool canDelete)
    {
        return permissionType switch
        {
            "Read" => canRead,
            "Edit" => canEdit,
            "Approve" => canApprove,
            "Delete" => canDelete,
            _ => false
        };
    }
}
