using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Interfaces;
using CMDocumentRepository.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CMDocumentRepository.Infrastructure.Repositories;

public class FolderRepository : Repository<Folder>, IFolderRepository
{
    public FolderRepository(AppDbContext context) : base(context) { }

    public async Task<List<Folder>> GetTreeAsync(Guid? organizationId)
    {
        var folders = await _dbSet.AsNoTracking()
            .Where(f => f.OrganizationId == organizationId)
            .OrderBy(f => f.Name)
            .ToListAsync();

        // Строим дерево вложенности через словарь (без рекурсивных запросов)
        var byId = folders.ToDictionary(f => f.Id);
        var roots = new List<Folder>();
        foreach (var folder in folders)
        {
            if (folder.ParentId.HasValue && byId.TryGetValue(folder.ParentId.Value, out var parent))
                parent.Children.Add(folder);
            else
                roots.Add(folder);
        }
        return roots;
    }

    public async Task<Folder?> GetWithChildrenAsync(Guid id)
    {
        return await _dbSet
            .Include(f => f.Children)
            .FirstOrDefaultAsync(f => f.Id == id);
    }

    public async Task<bool> NameExistsAsync(Guid? parentId, string name, Guid? excludeFolderId = null)
    {
        return await _dbSet.AnyAsync(f =>
            f.ParentId == parentId &&
            f.Name == name &&
            (excludeFolderId == null || f.Id != excludeFolderId));
    }

    public async Task<int> MoveDocumentsAsync(IEnumerable<Guid> documentIds, Guid? targetFolderId)
    {
        var ids = documentIds.ToList();
        if (ids.Count == 0) return 0;

        var documents = await _context.Documents
            .Where(d => ids.Contains(d.Id))
            .ToListAsync();

        foreach (var document in documents)
        {
            document.FolderId = targetFolderId;
        }
        await _context.SaveChangesAsync();
        return documents.Count;
    }
}
