using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Domain.Interfaces;

namespace CMDocumentRepository.Application.Queries;

/// <summary>
/// Batch-заполнение колонки «Доступы» в списках документов
/// (пользователи с выданными правами) без N+1 запросов.
/// </summary>
public static class DocumentPermissionFiller
{
    public static async Task FillAsync(
        IEnumerable<DocumentDto> documents,
        IDocumentPermissionRepository permissionRepository,
        IUserRepository userRepository)
    {
        var docs = documents.ToList();
        if (docs.Count == 0) return;

        var permissions = (await permissionRepository.GetByDocumentIdsAsync(docs.Select(d => d.Id))).ToList();
        if (permissions.Count == 0) return;

        var users = (await userRepository.GetAllAsync()).ToDictionary(u => u.Id);

        foreach (var doc in docs)
        {
            doc.Permissions = permissions
                .Where(p => p.DocumentId == doc.Id)
                .Select(p => new DocumentPermissionDto
                {
                    Id = p.Id,
                    DocumentId = p.DocumentId,
                    UserId = p.UserId,
                    UserName = users.TryGetValue(p.UserId, out var u) ? $"{u.LastName} {u.FirstName}".Trim() : "—",
                    CanRead = p.CanRead,
                    CanEdit = p.CanEdit,
                    CanApprove = p.CanApprove,
                    CanDelete = p.CanDelete
                })
                .ToList();
        }
    }
}
