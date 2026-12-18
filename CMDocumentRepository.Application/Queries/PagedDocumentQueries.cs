using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Domain.Enums;
using CMDocumentRepository.Domain.Interfaces;
using MediatR;

namespace CMDocumentRepository.Application.Queries;

public record GetPagedDocumentsQuery : IRequest<PagedResult<DocumentDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? Keyword { get; init; }
    public DocumentStatus? Status { get; init; }
    public Guid? CategoryId { get; init; }
    public Guid? DocumentTypeId { get; init; }
    public Guid? CreatedBy { get; init; }
    public Guid? OrganizationId { get; init; }
    /// <summary>Фильтр по папке: null — без фильтра (все документы), значение — документы указанной папки</summary>
    public Guid? FolderId { get; init; }
}

public class GetPagedDocumentsQueryHandler : IRequestHandler<GetPagedDocumentsQuery, PagedResult<DocumentDto>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IDocumentTypeRepository _typeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IDocumentPermissionRepository _permissionRepository;
    private readonly IFolderPermissionRepository _folderPermissionRepository;
    private readonly IFolderRepository _folderRepository;
    private readonly ISearchService? _searchService;

    public GetPagedDocumentsQueryHandler(
        IDocumentRepository documentRepository,
        ICategoryRepository categoryRepository,
        IDocumentTypeRepository typeRepository,
        IUserRepository userRepository,
        IDocumentPermissionRepository permissionRepository,
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository,
        ISearchService? searchService = null)
    {
        _documentRepository = documentRepository;
        _categoryRepository = categoryRepository;
        _typeRepository = typeRepository;
        _userRepository = userRepository;
        _permissionRepository = permissionRepository;
        _folderPermissionRepository = folderPermissionRepository;
        _folderRepository = folderRepository;
        _searchService = searchService;
    }

    public async Task<PagedResult<DocumentDto>> Handle(GetPagedDocumentsQuery request, CancellationToken cancellationToken)
    {
        List<Domain.Entities.Document> items;
        int totalCount;

        // Если есть ключевое слово — используем FTS
        if (!string.IsNullOrWhiteSpace(request.Keyword) && _searchService != null)
        {
            var ftsResults = await _searchService.FullTextSearchAsync(
                request.Keyword,
                request.Status,
                request.CategoryId,
                request.DocumentTypeId,
                limit: 1000);

            // Фильтр по организации (scope)
            if (request.OrganizationId.HasValue)
                ftsResults = ftsResults.Where(d => d.OrganizationId == request.OrganizationId.Value);

            // Фильтр по папке
            if (request.FolderId.HasValue)
                ftsResults = ftsResults.Where(d => d.FolderId == request.FolderId.Value);

            // Не показываем удалённые документы
            ftsResults = ftsResults.Where(d => !d.IsDeleted);

            totalCount = ftsResults.Count();
            items = ftsResults
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToList();
        }
        else
        {
            var result = await _documentRepository.GetPagedAsync(
                request.PageNumber,
                request.PageSize,
                request.Keyword,
                request.Status,
                request.CategoryId,
                request.DocumentTypeId,
                request.CreatedBy,
                request.OrganizationId,
                request.FolderId);

            items = result.Items;
            totalCount = result.TotalCount;
        }

        var dtos = new List<DocumentDto>();
        foreach (var doc in items)
        {
            var category = await _categoryRepository.GetByIdAsync(doc.CategoryId);
            var type = await _typeRepository.GetByIdAsync(doc.DocumentTypeId);
            var creator = await _userRepository.GetByIdAsync(doc.CreatedBy);

            dtos.Add(new DocumentDto
            {
                Id = doc.Id,
                DocumentNumber = doc.DocumentNumber,
                Title = doc.Title,
                Description = doc.Description,
                CategoryId = doc.CategoryId,
                CategoryName = category?.Name ?? string.Empty,
                DocumentTypeId = doc.DocumentTypeId,
                DocumentTypeName = type?.Name ?? string.Empty,
                Version = doc.Version,
                Status = doc.Status,
                CreatedBy = doc.CreatedBy,
                CreatorName = creator != null ? $"{creator.LastName} {creator.FirstName}" : string.Empty,
                CreatedAt = doc.CreatedAt,
                UpdatedAt = doc.UpdatedAt,
                ValidFrom = doc.ValidFrom,
                ValidUntil = doc.ValidUntil,
                FilePath = doc.FilePath,
                FileSize = doc.FileSize,
                FileName = doc.FileName,
                FileExtension = doc.FileExtension,
                InheritPermissions = doc.InheritPermissions,
                IsDeleted = doc.IsDeleted,
                FolderId = doc.FolderId
            });
        }

        // Колонка «Доступы»: пользователи с выданными правами
        await DocumentPermissionFiller.FillAsync(dtos, _permissionRepository, _folderPermissionRepository, _folderRepository, _userRepository);
        return PagedResult<DocumentDto>.Create(dtos, totalCount, request.PageNumber, request.PageSize);
    }
}
