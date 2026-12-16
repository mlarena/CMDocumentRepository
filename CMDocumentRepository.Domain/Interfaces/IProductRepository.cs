using CMDocumentRepository.Domain.Entities;

namespace CMDocumentRepository.Domain.Interfaces;

public interface IProductRepository : IRepository<Product>
{
    Task<IEnumerable<Product>> GetByOrganizationAsync(Guid organizationId);
    Task<Product?> GetWithDetailsAsync(Guid id);
    Task<bool> AddDocumentAsync(ProductDocument productDocument);
    Task<bool> RemoveDocumentAsync(Guid productDocumentId);
    Task<bool> AddCharacteristicAsync(ProductCharacteristic characteristic);
    Task<bool> RemoveCharacteristicAsync(Guid characteristicId);
}
