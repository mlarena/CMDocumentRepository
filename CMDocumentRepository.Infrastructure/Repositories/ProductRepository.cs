using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Interfaces;
using CMDocumentRepository.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CMDocumentRepository.Infrastructure.Repositories;

public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<Product>> GetByOrganizationAsync(Guid organizationId)
    {
        return await _dbSet
            .Where(p => p.OrganizationId == organizationId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Product?> GetWithDetailsAsync(Guid id)
    {
        return await _dbSet
            .Include(p => p.Organization)
            .Include(p => p.Characteristics.OrderBy(c => c.SortOrder))
            .Include(p => p.Documents)
                .ThenInclude(pd => pd.Document)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<bool> AddDocumentAsync(ProductDocument productDocument)
    {
        var exists = await _context.ProductDocuments
            .AnyAsync(pd => pd.ProductId == productDocument.ProductId && pd.DocumentId == productDocument.DocumentId);
        if (exists) return false;

        await _context.ProductDocuments.AddAsync(productDocument);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveDocumentAsync(Guid productDocumentId)
    {
        var item = await _context.ProductDocuments.FindAsync(productDocumentId);
        if (item == null) return false;

        _context.ProductDocuments.Remove(item);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AddCharacteristicAsync(ProductCharacteristic characteristic)
    {
        await _context.ProductCharacteristics.AddAsync(characteristic);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveCharacteristicAsync(Guid characteristicId)
    {
        var item = await _context.ProductCharacteristics.FindAsync(characteristicId);
        if (item == null) return false;

        _context.ProductCharacteristics.Remove(item);
        await _context.SaveChangesAsync();
        return true;
    }
}
