using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Enums;
using CMDocumentRepository.Domain.Interfaces;
using CMDocumentRepository.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CMDocumentRepository.Infrastructure.Repositories;

public class DocumentRepository : Repository<Document>, IDocumentRepository
{
    public DocumentRepository(AppDbContext context) : base(context) { }

    public async Task<Document?> GetByNumberAsync(string documentNumber)
    {
        return await _dbSet.FirstOrDefaultAsync(d => d.DocumentNumber == documentNumber);
    }

    public async Task<IEnumerable<Document>> GetByStatusAsync(DocumentStatus status)
    {
        return await _dbSet
            .Where(d => d.Status == status && !d.IsDeleted)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Document>> GetByCategoryAsync(Guid categoryId)
    {
        return await _dbSet
            .Where(d => d.CategoryId == categoryId && !d.IsDeleted)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Document>> GetByTypeAsync(Guid documentTypeId)
    {
        return await _dbSet
            .Where(d => d.DocumentTypeId == documentTypeId && !d.IsDeleted)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Document>> GetByCreatorAsync(Guid userId)
    {
        return await _dbSet
            .Where(d => d.CreatedBy == userId && !d.IsDeleted)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Document>> GetAccessibleToUserAsync(Guid userId)
    {
        // Папки, на которые пользователю выданы права, и все их подпапки (наследование вниз по дереву)
        var grantedFolderIds = await _context.FolderPermissions.AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => p.FolderId)
            .ToListAsync();

        var accessibleFolderIds = new HashSet<Guid>();
        if (grantedFolderIds.Count > 0)
        {
            var folders = await _context.Folders.AsNoTracking()
                .Select(f => new { f.Id, f.ParentId })
                .ToListAsync();
            var childrenByParent = folders
                .Where(f => f.ParentId.HasValue)
                .GroupBy(f => f.ParentId!.Value)
                .ToDictionary(g => g.Key, g => g.Select(f => f.Id).ToList());

            var queue = new Queue<Guid>(grantedFolderIds);
            while (queue.Count > 0)
            {
                var id = queue.Dequeue();
                if (!accessibleFolderIds.Add(id)) continue;
                if (childrenByParent.TryGetValue(id, out var children))
                {
                    foreach (var childId in children) queue.Enqueue(childId);
                }
            }
        }

        // Документы пользователя: созданные им, с индивидуальными правами
        // или наследующие права доступной папки
        return await _dbSet
            .Where(d => !d.IsDeleted &&
                (d.CreatedBy == userId ||
                 d.Permissions.Any(p => p.UserId == userId) ||
                 (d.InheritPermissions && d.FolderId.HasValue && accessibleFolderIds.Contains(d.FolderId.Value))))
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Document>> SearchAsync(
        string keyword,
        DocumentStatus? status,
        Guid? categoryId,
        Guid? documentTypeId,
        DateTime? dateFrom,
        DateTime? dateTo)
    {
        var query = _dbSet.Where(d => !d.IsDeleted).AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(d =>
                d.Title.Contains(keyword) ||
                d.Description!.Contains(keyword) ||
                d.DocumentNumber.Contains(keyword));
        }

        if (status.HasValue)
            query = query.Where(d => d.Status == status.Value);

        if (categoryId.HasValue)
            query = query.Where(d => d.CategoryId == categoryId.Value);

        if (documentTypeId.HasValue)
            query = query.Where(d => d.DocumentTypeId == documentTypeId.Value);

        if (dateFrom.HasValue)
            query = query.Where(d => d.CreatedAt >= dateFrom.Value);

        if (dateTo.HasValue)
            query = query.Where(d => d.CreatedAt <= dateTo.Value);

        return await query.AsNoTracking().ToListAsync();
    }

    public async Task<string> GetNextDocumentNumberAsync(string prefix, int year)
    {
        var lastNumber = await _dbSet
            .Where(d => d.DocumentNumber.StartsWith($"{prefix}-{year}"))
            .OrderByDescending(d => d.DocumentNumber)
            .Select(d => d.DocumentNumber)
            .FirstOrDefaultAsync();

        if (string.IsNullOrEmpty(lastNumber))
        {
            return $"{prefix}-{year}-001";
        }

        var parts = lastNumber.Split('-');
        if (parts.Length == 3 && int.TryParse(parts[2], out var number))
        {
            return $"{prefix}-{year}-{(number + 1):D3}";
        }

        return $"{prefix}-{year}-001";
    }

    public async Task<(List<Document> Items, int TotalCount)> GetPagedAsync(
        int pageNumber, int pageSize, string? keyword, DocumentStatus? status,
        Guid? categoryId, Guid? documentTypeId, Guid? createdBy, Guid? organizationId = null,
        Guid? folderId = null)
    {
        var query = _dbSet.Where(d => !d.IsDeleted).AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(d =>
                d.Title.Contains(keyword) ||
                d.Description!.Contains(keyword) ||
                d.DocumentNumber.Contains(keyword));
        }

        if (status.HasValue)
            query = query.Where(d => d.Status == status.Value);

        if (categoryId.HasValue)
            query = query.Where(d => d.CategoryId == categoryId.Value);

        if (documentTypeId.HasValue)
            query = query.Where(d => d.DocumentTypeId == documentTypeId.Value);

        if (createdBy.HasValue)
            query = query.Where(d => d.CreatedBy == createdBy.Value);

        // Scope: фильтрация по текущей организации
        if (organizationId.HasValue)
            query = query.Where(d => d.OrganizationId == organizationId.Value);

        // Фильтр по папке
        if (folderId.HasValue)
            query = query.Where(d => d.FolderId == folderId.Value);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(d => d.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<List<Document>> GetSuggestionsByTitleAsync(string term, int limit)
    {
        // Автокомплит: последние документы, название которых содержит введённый текст (без учёта регистра)
        var lowerTerm = term.ToLower();
        return await _dbSet
            .Where(d => !d.IsDeleted && d.Title.ToLower().Contains(lowerTerm))
            .OrderByDescending(d => d.CreatedAt)
            .Take(limit)
            .AsNoTracking()
            .ToListAsync();
    }
}
