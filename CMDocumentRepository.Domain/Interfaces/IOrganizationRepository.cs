using CMDocumentRepository.Domain.Entities;

namespace CMDocumentRepository.Domain.Interfaces;

public interface IOrganizationRepository : IRepository<Organization>
{
    Task<Organization?> GetByShortNameAsync(string shortName);
    Task<bool> ShortNameExistsAsync(string shortName);
}
