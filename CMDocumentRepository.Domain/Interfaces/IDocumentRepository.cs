using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Enums;

namespace CMDocumentRepository.Domain.Interfaces;

public interface IDocumentRepository : IRepository<Document>
{
    Task<Document?> GetByNumberAsync(string documentNumber);
    Task<IEnumerable<Document>> GetByStatusAsync(DocumentStatus status);
    Task<IEnumerable<Document>> GetByCategoryAsync(Guid categoryId);
    Task<IEnumerable<Document>> GetByTypeAsync(Guid documentTypeId);
    Task<IEnumerable<Document>> GetByCreatorAsync(Guid userId);
    Task<IEnumerable<Document>> GetAccessibleToUserAsync(Guid userId);
    Task<IEnumerable<Document>> SearchAsync(string keyword, DocumentStatus? status, Guid? categoryId, Guid? documentTypeId, DateTime? dateFrom, DateTime? dateTo);
    Task<string> GetNextDocumentNumberAsync(string prefix, int year);
    Task<(List<Document> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize, string? keyword, DocumentStatus? status, Guid? categoryId, Guid? documentTypeId, Guid? createdBy, Guid? organizationId = null, Guid? folderId = null);
    Task<List<Document>> GetSuggestionsByTitleAsync(string term, int limit);
}
