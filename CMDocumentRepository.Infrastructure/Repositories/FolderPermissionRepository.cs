using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Interfaces;
using CMDocumentRepository.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CMDocumentRepository.Infrastructure.Repositories;

public class FolderPermissionRepository : Repository<FolderPermission>, IFolderPermissionRepository
{
    public FolderPermissionRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<FolderPermission>> GetByFolderIdAsync(Guid folderId)
    {
        return await _dbSet
            .Where(fp => fp.FolderId == folderId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<FolderPermission>> GetByFolderIdsAsync(IEnumerable<Guid> folderIds)
    {
        var ids = folderIds.ToList();
        return await _dbSet
            .Where(fp => ids.Contains(fp.FolderId))
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<FolderPermission>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .Where(fp => fp.UserId == userId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<FolderPermission?> GetByFolderAndUserAsync(Guid folderId, Guid userId)
    {
        return await _dbSet
            .FirstOrDefaultAsync(fp => fp.FolderId == folderId && fp.UserId == userId);
    }
}
