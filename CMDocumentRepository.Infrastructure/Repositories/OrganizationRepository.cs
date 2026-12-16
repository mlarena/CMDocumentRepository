using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Interfaces;
using CMDocumentRepository.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CMDocumentRepository.Infrastructure.Repositories;

public class OrganizationRepository : Repository<Organization>, IOrganizationRepository
{
    public OrganizationRepository(AppDbContext context) : base(context) { }

    public async Task<Organization?> GetByShortNameAsync(string shortName)
    {
        return await _dbSet.FirstOrDefaultAsync(o => o.ShortName == shortName);
    }

    public async Task<bool> ShortNameExistsAsync(string shortName)
    {
        return await _dbSet.AnyAsync(o => o.ShortName == shortName);
    }
}
