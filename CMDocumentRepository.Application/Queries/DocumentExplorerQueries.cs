using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Application.Queries;
using CMDocumentRepository.Domain.Enums;
using CMDocumentRepository.Domain.Interfaces;
using MediatR;

namespace CMDocumentRepository.Application.Queries;

/// <summary>
/// Проводник: дерево папок с документами внутри (документы отображаются сразу в папках).
/// </summary>
public record GetDocumentExplorerQuery : IRequest<DocumentExplorerDto>
{
    public Guid? OrganizationId { get; init; }
    public Guid? UserId { get; init; }
    /// <summary>Режим списка: All | My | ForApproval | Trash</summary>
    public string Mode { get; init; } = "All";
    public DocumentStatus? Status { get; init; }
    public Guid? CategoryId { get; init; }
    public Guid? DocumentTypeId { get; init; }
    public string? Keyword { get; init; }
}

public class GetDocumentExplorerQueryHandler : IRequestHandler<GetDocumentExplorerQuery, DocumentExplorerDto>
{
    private readonly IMediator _mediator;
    private readonly IFolderPermissionRepository _folderPermissionRepository;
    private readonly IFolderRepository _folderRepository;
    private readonly IUserRepository _userRepository;

    public GetDocumentExplorerQueryHandler(
        IMediator mediator,
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository,
        IUserRepository userRepository)
    {
        _mediator = mediator;
        _folderPermissionRepository = folderPermissionRepository;
        _folderRepository = folderRepository;
        _userRepository = userRepository;
    }

    public async Task<DocumentExplorerDto> Handle(GetDocumentExplorerQuery request, CancellationToken cancellationToken)
    {
        // Получаем документы в зависимости от режима списка
        List<DocumentDto> documents = request.Mode switch
        {
            "My" => await _mediator.Send(new GetMyDocumentsQuery
            {
                UserId = request.UserId ?? Guid.Empty,
                OrganizationId = request.OrganizationId
            }, cancellationToken),
            "ForApproval" => await _mediator.Send(new GetDocumentsForApprovalQuery
            {
                UserId = request.UserId ?? Guid.Empty,
                OrganizationId = request.OrganizationId
            }, cancellationToken),
            "Trash" => await _mediator.Send(new GetDeletedDocumentsQuery
            {
                OrganizationId = request.OrganizationId
            }, cancellationToken),
            _ => (await _mediator.Send(new GetPagedDocumentsQuery
            {
                PageNumber = 1,
                PageSize = 1000,
                OrganizationId = request.OrganizationId
            }, cancellationToken)).Items
        };

        // Фильтры применяются к документам на всех уровнях дерева
        IEnumerable<DocumentDto> filtered = documents;
        if (request.Status.HasValue)
            filtered = filtered.Where(d => d.Status == request.Status.Value);
        if (request.CategoryId.HasValue)
            filtered = filtered.Where(d => d.CategoryId == request.CategoryId.Value);
        if (request.DocumentTypeId.HasValue)
            filtered = filtered.Where(d => d.DocumentTypeId == request.DocumentTypeId.Value);
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var kw = request.Keyword.Trim();
            filtered = filtered.Where(d =>
                (d.Title?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (d.DocumentNumber?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (d.Description?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false));
        }
        var docs = filtered.ToList();

        // Дерево папок организации
        var folderTree = await _mediator.Send(new GetFolderTreeQuery
        {
            OrganizationId = request.OrganizationId
        }, cancellationToken);

        // Группировка документов по папкам; документы с неизвестной папкой показываем в корне
        var docsByFolder = docs
            .Where(d => d.FolderId.HasValue)
            .GroupBy(d => d.FolderId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var knownFolderIds = CollectFolderIds(folderTree);

        var explorer = new DocumentExplorerDto
        {
            RootDocuments = docs.Where(d => !d.FolderId.HasValue || !knownFolderIds.Contains(d.FolderId.Value)).ToList(),
            Folders = folderTree.Select(f => BuildNode(f, 0, string.Empty, docsByFolder)).ToList(),
            TotalDocumentCount = docs.Count
        };

        // Эффективные права на папки (с учётом наследования) — для колонки «Доступы»
        await FolderPermissionFiller.FillAsync(
            explorer.Folders, _folderPermissionRepository, _folderRepository, _userRepository);

        return explorer;
    }

    private static HashSet<Guid> CollectFolderIds(List<FolderDto> folders)
    {
        var ids = new HashSet<Guid>();
        foreach (var folder in folders)
        {
            ids.Add(folder.Id);
            ids.UnionWith(CollectFolderIds(folder.Children));
        }
        return ids;
    }

    private static ExplorerNodeDto BuildNode(FolderDto folder, int level, string parentPath, Dictionary<Guid, List<DocumentDto>> docsByFolder)
    {
        var path = string.IsNullOrEmpty(parentPath) ? folder.Id.ToString() : parentPath + "/" + folder.Id;
        return new ExplorerNodeDto
        {
            Id = folder.Id,
            Name = folder.Name,
            ParentId = folder.ParentId,
            Level = level,
            Path = path,
            Documents = docsByFolder.TryGetValue(folder.Id, out var docs) ? docs : new List<DocumentDto>(),
            Children = folder.Children.Select(c => BuildNode(c, level + 1, path, docsByFolder)).ToList()
        };
    }
}
