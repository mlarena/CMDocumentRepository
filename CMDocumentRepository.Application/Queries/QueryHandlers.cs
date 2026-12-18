using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Domain.Enums;
using CMDocumentRepository.Domain.Interfaces;
using MediatR;

namespace CMDocumentRepository.Application.Queries;

public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserDto?>
{
    private readonly IUserRepository _repository;
    public GetUserByIdQueryHandler(IUserRepository repository) => _repository = repository;

    public async Task<UserDto?> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await _repository.GetByIdAsync(request.Id);
        if (user == null) return null;

        return new UserDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            MiddleName = user.MiddleName,
            Role = user.Role,
            IsActive = user.IsActive,
            IsLocked = user.IsLocked,
            LockedUntil = user.LockedUntil,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt
        };
    }
}

public class GetAllUsersQueryHandler : IRequestHandler<GetAllUsersQuery, List<UserDto>>
{
    private readonly IUserRepository _repository;
    public GetAllUsersQueryHandler(IUserRepository repository) => _repository = repository;

    public async Task<List<UserDto>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await _repository.GetAllAsync();

        if (request.Role.HasValue)
            users = users.Where(u => u.Role == request.Role.Value);

        if (request.IsActive.HasValue)
            users = users.Where(u => u.IsActive == request.IsActive.Value);

        return users.Select(u => new UserDto
        {
            Id = u.Id,
            UserName = u.UserName,
            Email = u.Email,
            FirstName = u.FirstName,
            LastName = u.LastName,
            MiddleName = u.MiddleName,
            Role = u.Role,
            IsActive = u.IsActive,
            IsLocked = u.IsLocked,
            CreatedAt = u.CreatedAt,
            LastLoginAt = u.LastLoginAt
        }).ToList();
    }
}

public class GetUserByUserNameQueryHandler : IRequestHandler<GetUserByUserNameQuery, UserDto?>
{
    private readonly IUserRepository _repository;
    public GetUserByUserNameQueryHandler(IUserRepository repository) => _repository = repository;

    public async Task<UserDto?> Handle(GetUserByUserNameQuery request, CancellationToken cancellationToken)
    {
        var user = await _repository.GetByUserNameAsync(request.UserName);
        if (user == null) return null;

        return new UserDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            MiddleName = user.MiddleName,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }
}

public class GetDocumentByIdQueryHandler : IRequestHandler<GetDocumentByIdQuery, DocumentDto?>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IDocumentTypeRepository _typeRepository;
    private readonly IUserRepository _userRepository;

    public GetDocumentByIdQueryHandler(
        IDocumentRepository documentRepository,
        ICategoryRepository categoryRepository,
        IDocumentTypeRepository typeRepository,
        IUserRepository userRepository)
    {
        _documentRepository = documentRepository;
        _categoryRepository = categoryRepository;
        _typeRepository = typeRepository;
        _userRepository = userRepository;
    }

    public async Task<DocumentDto?> Handle(GetDocumentByIdQuery request, CancellationToken cancellationToken)
    {
        var doc = await _documentRepository.GetByIdAsync(request.Id);
        if (doc == null) return null;

        var category = await _categoryRepository.GetByIdAsync(doc.CategoryId);
        var type = await _typeRepository.GetByIdAsync(doc.DocumentTypeId);
        var creator = await _userRepository.GetByIdAsync(doc.CreatedBy);

        return new DocumentDto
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
            ApprovedBy = doc.ApprovedBy,
            ApprovedAt = doc.ApprovedAt,
            ValidFrom = doc.ValidFrom,
            ValidUntil = doc.ValidUntil,
            FilePath = doc.FilePath,
            FileName = doc.FileName,
            FileSize = doc.FileSize,
            FileExtension = doc.FileExtension,
            InheritPermissions = doc.InheritPermissions,
            IsDeleted = doc.IsDeleted, FolderId = doc.FolderId,
            DeletedAt = doc.DeletedAt
        };
    }
}

public class GetAllDocumentsQueryHandler : IRequestHandler<GetAllDocumentsQuery, List<DocumentDto>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IDocumentTypeRepository _typeRepository;
    private readonly IUserRepository _userRepository;

    public GetAllDocumentsQueryHandler(
        IDocumentRepository documentRepository,
        ICategoryRepository categoryRepository,
        IDocumentTypeRepository typeRepository,
        IUserRepository userRepository)
    {
        _documentRepository = documentRepository;
        _categoryRepository = categoryRepository;
        _typeRepository = typeRepository;
        _userRepository = userRepository;
    }

    public async Task<List<DocumentDto>> Handle(GetAllDocumentsQuery request, CancellationToken cancellationToken)
    {
        var docs = await _documentRepository.SearchAsync(
            string.Empty, request.Status, request.CategoryId, request.DocumentTypeId, null, null);

        var result = new List<DocumentDto>();
        foreach (var doc in docs)
        {
            var category = await _categoryRepository.GetByIdAsync(doc.CategoryId);
            var type = await _typeRepository.GetByIdAsync(doc.DocumentTypeId);
            var creator = await _userRepository.GetByIdAsync(doc.CreatedBy);

            result.Add(new DocumentDto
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
            IsDeleted = doc.IsDeleted, FolderId = doc.FolderId
            });
        }

        return result;
    }
}

public class GetDocumentSuggestionsQueryHandler : IRequestHandler<GetDocumentSuggestionsQuery, List<DocumentDto>>
{
    private readonly IDocumentRepository _documentRepository;

    public GetDocumentSuggestionsQueryHandler(IDocumentRepository documentRepository)
    {
        _documentRepository = documentRepository;
    }

    public async Task<List<DocumentDto>> Handle(GetDocumentSuggestionsQuery request, CancellationToken cancellationToken)
    {
        var term = request.Term.Trim();
        if (term.Length < 3)
            return new List<DocumentDto>();

        // Лёгкая выборка без N+1: для автокомплита достаточно основных полей
        var docs = await _documentRepository.GetSuggestionsByTitleAsync(term, request.Limit);

        return docs.Select(d => new DocumentDto
        {
            Id = d.Id,
            DocumentNumber = d.DocumentNumber,
            Title = d.Title,
            Description = d.Description,
            CategoryId = d.CategoryId,
            DocumentTypeId = d.DocumentTypeId,
            Version = d.Version,
            Status = d.Status,
            CreatedBy = d.CreatedBy,
            CreatedAt = d.CreatedAt,
            UpdatedAt = d.UpdatedAt,
            ValidFrom = d.ValidFrom,
            ValidUntil = d.ValidUntil,
            FileSize = d.FileSize,
            FileName = d.FileName,
            FileExtension = d.FileExtension,
            InheritPermissions = d.InheritPermissions,
            IsDeleted = d.IsDeleted, FolderId = d.FolderId
        }).ToList();
    }
}

public class SearchDocumentsQueryHandler : IRequestHandler<SearchDocumentsQuery, List<DocumentDto>>
{
    private readonly ISearchService _searchService;
    private readonly IDocumentRepository _documentRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IDocumentTypeRepository _typeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IDocumentPermissionRepository _permissionRepository;
    private readonly IFolderPermissionRepository _folderPermissionRepository;
    private readonly IFolderRepository _folderRepository;

    public SearchDocumentsQueryHandler(
        ISearchService searchService,
        IDocumentRepository documentRepository,
        ICategoryRepository categoryRepository,
        IDocumentTypeRepository typeRepository,
        IUserRepository userRepository,
        IDocumentPermissionRepository permissionRepository,
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository)
    {
        _searchService = searchService;
        _documentRepository = documentRepository;
        _categoryRepository = categoryRepository;
        _typeRepository = typeRepository;
        _userRepository = userRepository;
        _permissionRepository = permissionRepository;
        _folderPermissionRepository = folderPermissionRepository;
        _folderRepository = folderRepository;
    }

    public async Task<List<DocumentDto>> Handle(SearchDocumentsQuery request, CancellationToken cancellationToken)
    {
        List<Domain.Entities.Document> docs;
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            docs = (await _searchService.FullTextSearchAsync(
                request.Keyword,
                request.Status,
                request.CategoryId,
                request.DocumentTypeId,
                request.DateFrom,
                request.DateTo)).ToList();
        }
        else
        {
            // Поиск без ключевого слова — только по фильтрам
            docs = (await _documentRepository.GetAllAsync())
                .Where(d => !d.IsDeleted)
                .Where(d => !request.Status.HasValue || d.Status == request.Status.Value)
                .Where(d => !request.CategoryId.HasValue || d.CategoryId == request.CategoryId.Value)
                .Where(d => !request.DocumentTypeId.HasValue || d.DocumentTypeId == request.DocumentTypeId.Value)
                .Where(d => !request.DateFrom.HasValue || d.CreatedAt >= request.DateFrom.Value)
                .Where(d => !request.DateTo.HasValue || d.CreatedAt <= request.DateTo.Value)
                .ToList();
        }

        // Загружаем всех пользователей, категории и типы одним запросом
        var docIds = docs.Select(d => d.Id).ToList();
        var categoryIds = docs.Select(d => d.CategoryId).Distinct().ToList();
        var typeIds = docs.Select(d => d.DocumentTypeId).Distinct().ToList();
        var creatorIds = docs.Select(d => d.CreatedBy).Distinct().ToList();

        var categories = (await _categoryRepository.GetAllAsync()).ToDictionary(c => c.Id);
        var types = (await _typeRepository.GetAllAsync()).ToDictionary(t => t.Id);
        var users = (await _userRepository.GetAllAsync()).ToDictionary(u => u.Id);

        var result = new List<DocumentDto>();
        foreach (var doc in docs)
        {
            result.Add(new DocumentDto
            {
                Id = doc.Id,
                DocumentNumber = doc.DocumentNumber,
                Title = doc.Title,
                Description = doc.Description,
                CategoryId = doc.CategoryId,
                CategoryName = categories.TryGetValue(doc.CategoryId, out var cat) ? cat.Name : string.Empty,
                DocumentTypeId = doc.DocumentTypeId,
                DocumentTypeName = types.TryGetValue(doc.DocumentTypeId, out var typ) ? typ.Name : string.Empty,
                Version = doc.Version,
                Status = doc.Status,
                CreatedBy = doc.CreatedBy,
                CreatorName = users.TryGetValue(doc.CreatedBy, out var user) 
                    ? $"{user.LastName} {user.FirstName}" 
                    : string.Empty,
                CreatedAt = doc.CreatedAt,
                ValidFrom = doc.ValidFrom,
                ValidUntil = doc.ValidUntil,
                FilePath = doc.FilePath,
                FileSize = doc.FileSize,
                FileExtension = doc.FileExtension,
                FileName = doc.FileName,
                InheritPermissions = doc.InheritPermissions,
            IsDeleted = doc.IsDeleted, FolderId = doc.FolderId
            });
        }

        // Колонка «Доступы»: пользователи с выданными правами
        await DocumentPermissionFiller.FillAsync(result, _permissionRepository, _folderPermissionRepository, _folderRepository, _userRepository);
        return result;
    }
}

public class GetDocumentByNumberQueryHandler : IRequestHandler<GetDocumentByNumberQuery, DocumentDto?>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IDocumentTypeRepository _typeRepository;
    private readonly IUserRepository _userRepository;

    public GetDocumentByNumberQueryHandler(
        IDocumentRepository documentRepository,
        ICategoryRepository categoryRepository,
        IDocumentTypeRepository typeRepository,
        IUserRepository userRepository)
    {
        _documentRepository = documentRepository;
        _categoryRepository = categoryRepository;
        _typeRepository = typeRepository;
        _userRepository = userRepository;
    }

    public async Task<DocumentDto?> Handle(GetDocumentByNumberQuery request, CancellationToken cancellationToken)
    {
        var doc = await _documentRepository.GetByNumberAsync(request.DocumentNumber);
        if (doc == null) return null;

        var category = await _categoryRepository.GetByIdAsync(doc.CategoryId);
        var type = await _typeRepository.GetByIdAsync(doc.DocumentTypeId);
        var creator = await _userRepository.GetByIdAsync(doc.CreatedBy);

        return new DocumentDto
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
            ValidFrom = doc.ValidFrom,
            ValidUntil = doc.ValidUntil,
            FilePath = doc.FilePath,
            FileSize = doc.FileSize,
            FileName = doc.FileName,
            FileExtension = doc.FileExtension,
            InheritPermissions = doc.InheritPermissions,
            IsDeleted = doc.IsDeleted, FolderId = doc.FolderId
        };
    }
}

 public class GetDocumentVersionsQueryHandler : IRequestHandler<GetDocumentVersionsQuery, List<DocumentVersionDto>>
 {
     private readonly IDocumentVersionRepository _versionRepository;
     private readonly IUserRepository _userRepository;

     public GetDocumentVersionsQueryHandler(IDocumentVersionRepository versionRepository, IUserRepository userRepository)
     {
         _versionRepository = versionRepository;
         _userRepository = userRepository;
     }

     public async Task<List<DocumentVersionDto>> Handle(GetDocumentVersionsQuery request, CancellationToken cancellationToken)
     {
         var versions = await _versionRepository.GetByDocumentIdAsync(request.DocumentId);

         var userIds = versions.Select(v => v.CreatedBy).Distinct().ToList();
         var users = await _userRepository.GetAllAsync();
         var userDict = users.ToDictionary(u => u.Id);

         return versions.Select(v => new DocumentVersionDto
         {
             Id = v.Id,
             DocumentId = v.DocumentId,
             VersionNumber = v.VersionNumber,
             IsMajorVersion = v.IsMajorVersion,
             FileName = v.FileName,
             FilePath = v.FilePath,
             FileSize = v.FileSize,
             CreatedBy = v.CreatedBy,
             CreatedAt = v.CreatedAt,
             ChangeComment = v.ChangeComment,
             CreatorName = userDict.TryGetValue(v.CreatedBy, out var user)
                 ? $"{user.LastName} {user.FirstName}"
                 : string.Empty
         }).ToList();
    }
}

public class GetAvailableApproversQueryHandler : IRequestHandler<GetAvailableApproversQuery, List<UserDto>>
{
    private readonly IUserRepository _userRepository;

    public GetAvailableApproversQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<List<UserDto>> Handle(GetAvailableApproversQuery request, CancellationToken cancellationToken)
    {
        var users = await _userRepository.GetAllAsync();
        return users
            .Where(u => u.IsActive && u.Role != Domain.Enums.UserRole.SuperAdmin)
            .Select(u => new UserDto
            {
                Id = u.Id,
                UserName = u.UserName,
                Email = u.Email,
                FirstName = u.FirstName,
                LastName = u.LastName,
                MiddleName = u.MiddleName,
                Role = u.Role,
                IsActive = u.IsActive
            })
            .ToList();
    }
}

public class GetMyDocumentsQueryHandler : IRequestHandler<GetMyDocumentsQuery, List<DocumentDto>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IDocumentTypeRepository _typeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IDocumentPermissionRepository _permissionRepository;
    private readonly IFolderPermissionRepository _folderPermissionRepository;
    private readonly IFolderRepository _folderRepository;

    public GetMyDocumentsQueryHandler(
        IDocumentRepository documentRepository,
        ICategoryRepository categoryRepository,
        IDocumentTypeRepository typeRepository,
        IUserRepository userRepository,
        IDocumentPermissionRepository permissionRepository,
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository)
    {
        _documentRepository = documentRepository;
        _categoryRepository = categoryRepository;
        _typeRepository = typeRepository;
        _userRepository = userRepository;
        _permissionRepository = permissionRepository;
        _folderPermissionRepository = folderPermissionRepository;
        _folderRepository = folderRepository;
    }

    public async Task<List<DocumentDto>> Handle(GetMyDocumentsQuery request, CancellationToken cancellationToken)
    {
        // Все документы пользователя: созданные им ИЛИ с выданными ему правами (хоть какими)
        var docs = await _documentRepository.GetAccessibleToUserAsync(request.UserId);

        // Scope: фильтрация по текущей организации
        if (request.OrganizationId.HasValue)
            docs = docs.Where(d => d.OrganizationId == request.OrganizationId.Value).ToList();

        var categories = (await _categoryRepository.GetAllAsync()).ToDictionary(c => c.Id);
        var types = (await _typeRepository.GetAllAsync()).ToDictionary(t => t.Id);
        var users = (await _userRepository.GetAllAsync()).ToDictionary(u => u.Id);

        var result = new List<DocumentDto>();
        foreach (var doc in docs)
        {
            result.Add(new DocumentDto
            {
                Id = doc.Id,
                DocumentNumber = doc.DocumentNumber,
                Title = doc.Title,
                Description = doc.Description,
                OrganizationId = doc.OrganizationId,
                CategoryId = doc.CategoryId,
                CategoryName = categories.TryGetValue(doc.CategoryId, out var cat) ? cat.Name : "—",
                DocumentTypeId = doc.DocumentTypeId,
                DocumentTypeName = types.TryGetValue(doc.DocumentTypeId, out var typ) ? typ.Name : "—",
                Version = doc.Version,
                Status = doc.Status,
                CreatedBy = doc.CreatedBy,
                CreatorName = users.TryGetValue(doc.CreatedBy, out var creator) ? $"{creator.LastName} {creator.FirstName}" : "—",
                CreatedAt = doc.CreatedAt,
                ValidFrom = doc.ValidFrom,
                ValidUntil = doc.ValidUntil,
                FilePath = doc.FilePath,
                FileSize = doc.FileSize,
                FileName = doc.FileName,
                FileExtension = doc.FileExtension,
                InheritPermissions = doc.InheritPermissions,
            IsDeleted = doc.IsDeleted, FolderId = doc.FolderId
            });
        }

        // Колонка «Доступы»: пользователи с выданными правами
        await DocumentPermissionFiller.FillAsync(result, _permissionRepository, _folderPermissionRepository, _folderRepository, _userRepository);
        return result;
    }
}

public class GetDocumentsForApprovalQueryHandler : IRequestHandler<GetDocumentsForApprovalQuery, List<DocumentDto>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IDocumentTypeRepository _typeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IDocumentPermissionRepository _permissionRepository;
    private readonly IFolderPermissionRepository _folderPermissionRepository;
    private readonly IFolderRepository _folderRepository;

    public GetDocumentsForApprovalQueryHandler(
        IDocumentRepository documentRepository,
        ICategoryRepository categoryRepository,
        IDocumentTypeRepository typeRepository,
        IUserRepository userRepository,
        IDocumentPermissionRepository permissionRepository,
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository)
    {
        _documentRepository = documentRepository;
        _categoryRepository = categoryRepository;
        _typeRepository = typeRepository;
        _userRepository = userRepository;
        _permissionRepository = permissionRepository;
        _folderPermissionRepository = folderPermissionRepository;
        _folderRepository = folderRepository;
    }

    public async Task<List<DocumentDto>> Handle(GetDocumentsForApprovalQuery request, CancellationToken cancellationToken)
    {
        // Все документы, находящиеся на согласовании
        var docs = await _documentRepository.GetByStatusAsync(Domain.Enums.DocumentStatus.PendingApproval);

        // Scope: фильтрация по текущей организации
        if (request.OrganizationId.HasValue)
            docs = docs.Where(d => d.OrganizationId == request.OrganizationId.Value).ToList();

        var categories = (await _categoryRepository.GetAllAsync()).ToDictionary(c => c.Id, c => c.Name);
        var types = (await _typeRepository.GetAllAsync()).ToDictionary(t => t.Id, t => t.Name);
        var users = (await _userRepository.GetAllAsync()).ToDictionary(u => u.Id);

        var result = new List<DocumentDto>();
        foreach (var doc in docs)
        {
            categories.TryGetValue(doc.CategoryId, out var catName);
            types.TryGetValue(doc.DocumentTypeId, out var typeName);
            users.TryGetValue(doc.CreatedBy, out var creator);

            result.Add(new DocumentDto
            {
                Id = doc.Id,
                DocumentNumber = doc.DocumentNumber,
                Title = doc.Title,
                Description = doc.Description,
                OrganizationId = doc.OrganizationId,
                CategoryId = doc.CategoryId,
                CategoryName = catName ?? "—",
                DocumentTypeId = doc.DocumentTypeId,
                DocumentTypeName = typeName ?? "—",
                Version = doc.Version,
                Status = doc.Status,
                CreatedBy = doc.CreatedBy,
                CreatorName = creator != null ? $"{creator.LastName} {creator.FirstName}" : "—",
                CreatedAt = doc.CreatedAt,
                ValidFrom = doc.ValidFrom,
                ValidUntil = doc.ValidUntil,
                FilePath = doc.FilePath,
                FileSize = doc.FileSize,
                FileName = doc.FileName,
                FileExtension = doc.FileExtension,
                InheritPermissions = doc.InheritPermissions,
            IsDeleted = doc.IsDeleted, FolderId = doc.FolderId
            });
        }

        // Колонка «Доступы»: пользователи с выданными правами
        await DocumentPermissionFiller.FillAsync(result, _permissionRepository, _folderPermissionRepository, _folderRepository, _userRepository);
        return result;
    }
}

public class GetDeletedDocumentsQueryHandler : IRequestHandler<GetDeletedDocumentsQuery, List<DocumentDto>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IDocumentPermissionRepository _permissionRepository;
    private readonly IUserRepository _userRepository;
    private readonly IFolderPermissionRepository _folderPermissionRepository;
    private readonly IFolderRepository _folderRepository;

    public GetDeletedDocumentsQueryHandler(
        IDocumentRepository documentRepository,
        IDocumentPermissionRepository permissionRepository,
        IUserRepository userRepository,
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository)
    {
        _documentRepository = documentRepository;
        _permissionRepository = permissionRepository;
        _userRepository = userRepository;
        _folderPermissionRepository = folderPermissionRepository;
        _folderRepository = folderRepository;
    }

    public async Task<List<DocumentDto>> Handle(GetDeletedDocumentsQuery request, CancellationToken cancellationToken)
    {
        var docs = await _documentRepository.GetAllAsync();
        var deleted = docs.Where(d => d.IsDeleted);

        // Scope: фильтрация по текущей организации
        if (request.OrganizationId.HasValue)
            deleted = deleted.Where(d => d.OrganizationId == request.OrganizationId.Value);

        var users = (await _userRepository.GetAllAsync()).ToDictionary(u => u.Id);
        var result = deleted.Select(doc => new DocumentDto
        {
            Id = doc.Id,
            DocumentNumber = doc.DocumentNumber,
            Title = doc.Title,
            Description = doc.Description,
            OrganizationId = doc.OrganizationId,
            CategoryId = doc.CategoryId,
            DocumentTypeId = doc.DocumentTypeId,
            Status = doc.Status,
            CreatedBy = doc.CreatedBy,
            CreatorName = users.TryGetValue(doc.CreatedBy, out var creator) ? $"{creator.LastName} {creator.FirstName}" : "—",
            CreatedAt = doc.CreatedAt,
            DeletedAt = doc.DeletedAt,
            FilePath = doc.FilePath,
            FileSize = doc.FileSize,
            FileName = doc.FileName,
            FileExtension = doc.FileExtension,
            InheritPermissions = doc.InheritPermissions,
            IsDeleted = true, FolderId = doc.FolderId
        }).ToList();

        // Колонка «Доступы»: пользователи с выданными правами
        await DocumentPermissionFiller.FillAsync(result, _permissionRepository, _folderPermissionRepository, _folderRepository, _userRepository);
        return result;
    }
}

public class GetApprovalsByDocumentQueryHandler : IRequestHandler<GetApprovalsByDocumentQuery, List<ApprovalDto>>
{
    private readonly IApprovalRepository _approvalRepository;
    private readonly IUserRepository _userRepository;

    public GetApprovalsByDocumentQueryHandler(IApprovalRepository approvalRepository, IUserRepository userRepository)
    {
        _approvalRepository = approvalRepository;
        _userRepository = userRepository;
    }

    public async Task<List<ApprovalDto>> Handle(GetApprovalsByDocumentQuery request, CancellationToken cancellationToken)
    {
        var approvals = await _approvalRepository.GetByDocumentIdAsync(request.DocumentId);

        return approvals.Select(a => new ApprovalDto
        {
            Id = a.Id,
            DocumentId = a.DocumentId,
            ApproverId = a.ApproverId,
            Status = a.Status,
            Comment = a.Comment,
            OrderNumber = a.OrderNumber,
            ApprovedAt = a.ApprovedAt,
            CreatedAt = a.CreatedAt
        }).ToList();
    }
}

public class GetPendingApprovalsQueryHandler : IRequestHandler<GetPendingApprovalsQuery, List<ApprovalDto>>
{
    private readonly IApprovalRepository _approvalRepository;
    private readonly IDocumentRepository _documentRepository;
    private readonly IUserRepository _userRepository;

    public GetPendingApprovalsQueryHandler(
        IApprovalRepository approvalRepository,
        IDocumentRepository documentRepository,
        IUserRepository userRepository)
    {
        _approvalRepository = approvalRepository;
        _documentRepository = documentRepository;
        _userRepository = userRepository;
    }

    public async Task<List<ApprovalDto>> Handle(GetPendingApprovalsQuery request, CancellationToken cancellationToken)
    {
        var approvals = await _approvalRepository.GetPendingByApproverAsync(request.ApproverId);
        var result = new List<ApprovalDto>();

        foreach (var a in approvals)
        {
            var doc = await _documentRepository.GetByIdAsync(a.DocumentId);
            var approver = await _userRepository.GetByIdAsync(a.ApproverId);

            result.Add(new ApprovalDto
            {
                Id = a.Id,
                DocumentId = a.DocumentId,
                DocumentNumber = doc?.DocumentNumber ?? string.Empty,
                DocumentTitle = doc?.Title ?? string.Empty,
                ApproverId = a.ApproverId,
                ApproverName = approver != null ? $"{approver.LastName} {approver.FirstName}" : string.Empty,
                Status = a.Status,
                Comment = a.Comment,
                OrderNumber = a.OrderNumber,
                ApprovedAt = a.ApprovedAt,
                CreatedAt = a.CreatedAt
            });
        }

        return result;
    }
}

public class GetMyApprovalsQueryHandler : IRequestHandler<GetMyApprovalsQuery, List<ApprovalDto>>
{
    private readonly IApprovalRepository _approvalRepository;
    private readonly IDocumentRepository _documentRepository;
    private readonly IUserRepository _userRepository;

    public GetMyApprovalsQueryHandler(
        IApprovalRepository approvalRepository,
        IDocumentRepository documentRepository,
        IUserRepository userRepository)
    {
        _approvalRepository = approvalRepository;
        _documentRepository = documentRepository;
        _userRepository = userRepository;
    }

    public async Task<List<ApprovalDto>> Handle(GetMyApprovalsQuery request, CancellationToken cancellationToken)
    {
        var approvals = await _approvalRepository.GetByApproverIdAsync(request.ApproverId);
        var result = new List<ApprovalDto>();

        foreach (var a in approvals)
        {
            var doc = await _documentRepository.GetByIdAsync(a.DocumentId);

            result.Add(new ApprovalDto
            {
                Id = a.Id,
                DocumentId = a.DocumentId,
                DocumentNumber = doc?.DocumentNumber ?? string.Empty,
                DocumentTitle = doc?.Title ?? string.Empty,
                ApproverId = a.ApproverId,
                Status = a.Status,
                Comment = a.Comment,
                OrderNumber = a.OrderNumber,
                ApprovedAt = a.ApprovedAt,
                CreatedAt = a.CreatedAt
            });
        }

        return result;
    }
}

public class GetTaskByIdQueryHandler : IRequestHandler<GetTaskByIdQuery, TaskDto?>
{
    private readonly ITaskRepository _taskRepository;
    private readonly IUserRepository _userRepository;

    public GetTaskByIdQueryHandler(ITaskRepository taskRepository, IUserRepository userRepository)
    {
        _taskRepository = taskRepository;
        _userRepository = userRepository;
    }

    public async Task<TaskDto?> Handle(GetTaskByIdQuery request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(request.Id);
        if (task == null) return null;

        var creator = await _userRepository.GetByIdAsync(task.CreatedBy);
        string? assigneeName = null;
        if (task.AssigneeId.HasValue)
        {
            var assignee = await _userRepository.GetByIdAsync(task.AssigneeId.Value);
            if (assignee != null) assigneeName = $"{assignee.LastName} {assignee.FirstName}";
        }

        return new TaskDto
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            Priority = task.Priority,
            Status = task.Status,
            AssigneeId = task.AssigneeId,
            AssigneeName = assigneeName,
            CreatedBy = task.CreatedBy,
            CreatorName = creator != null ? $"{creator.LastName} {creator.FirstName}" : string.Empty,
            CreatedAt = task.CreatedAt,
            DueDate = task.DueDate,
            OrderNumber = task.OrderNumber,
            DocumentId = task.DocumentId
        };
    }
}

public class GetAllTasksQueryHandler : IRequestHandler<GetAllTasksQuery, List<TaskDto>>
{
    private readonly ITaskRepository _taskRepository;
    private readonly IUserRepository _userRepository;

    public GetAllTasksQueryHandler(ITaskRepository taskRepository, IUserRepository userRepository)
    {
        _taskRepository = taskRepository;
        _userRepository = userRepository;
    }

    public async Task<List<TaskDto>> Handle(GetAllTasksQuery request, CancellationToken cancellationToken)
    {
        var tasks = await _taskRepository.GetAllAsync();

        if (request.Status.HasValue)
            tasks = tasks.Where(t => t.Status == request.Status.Value);
        if (request.AssigneeId.HasValue)
            tasks = tasks.Where(t => t.AssigneeId == request.AssigneeId.Value);
        if (request.Priority.HasValue)
            tasks = tasks.Where(t => t.Priority == request.Priority.Value);
        // Scope: фильтрация по текущей организации
        if (request.OrganizationId.HasValue)
            tasks = tasks.Where(t => t.OrganizationId == request.OrganizationId.Value);

        var users = (await _userRepository.GetAllAsync()).ToDictionary(u => u.Id);

        return tasks.Select(t => new TaskDto
        {
            Id = t.Id,
            Title = t.Title,
            Description = t.Description,
            Priority = t.Priority,
            Status = t.Status,
            AssigneeId = t.AssigneeId,
            AssigneeName = t.AssigneeId.HasValue && users.TryGetValue(t.AssigneeId.Value, out var assignee)
                ? $"{assignee.LastName} {assignee.FirstName}".Trim()
                : null,
            CreatedBy = t.CreatedBy,
            CreatorName = users.TryGetValue(t.CreatedBy, out var creator)
                ? $"{creator.LastName} {creator.FirstName}".Trim()
                : null,
            CreatedAt = t.CreatedAt,
            DueDate = t.DueDate,
            OrderNumber = t.OrderNumber,
            DocumentId = t.DocumentId
        }).ToList();
    }
}

public class GetTasksByStatusQueryHandler : IRequestHandler<GetTasksByStatusQuery, List<TaskDto>>
{
    private readonly ITaskRepository _taskRepository;

    public GetTasksByStatusQueryHandler(ITaskRepository taskRepository)
    {
        _taskRepository = taskRepository;
    }

    public async Task<List<TaskDto>> Handle(GetTasksByStatusQuery request, CancellationToken cancellationToken)
    {
        var tasks = await _taskRepository.GetByStatusAsync(request.Status);

        return tasks.Select(t => new TaskDto
        {
            Id = t.Id,
            Title = t.Title,
            Description = t.Description,
            Priority = t.Priority,
            Status = t.Status,
            AssigneeId = t.AssigneeId,
            CreatedBy = t.CreatedBy,
            CreatedAt = t.CreatedAt,
            DueDate = t.DueDate,
            OrderNumber = t.OrderNumber,
            DocumentId = t.DocumentId
        }).ToList();
    }
}

public class GetMyTasksQueryHandler : IRequestHandler<GetMyTasksQuery, List<TaskDto>>
{
    private readonly ITaskRepository _taskRepository;

    public GetMyTasksQueryHandler(ITaskRepository taskRepository)
    {
        _taskRepository = taskRepository;
    }

    public async Task<List<TaskDto>> Handle(GetMyTasksQuery request, CancellationToken cancellationToken)
    {
        var tasks = await _taskRepository.GetByAssigneeAsync(request.UserId);

        return tasks.Select(t => new TaskDto
        {
            Id = t.Id,
            Title = t.Title,
            Description = t.Description,
            Priority = t.Priority,
            Status = t.Status,
            AssigneeId = t.AssigneeId,
            CreatedBy = t.CreatedBy,
            CreatedAt = t.CreatedAt,
            DueDate = t.DueDate,
            OrderNumber = t.OrderNumber,
            DocumentId = t.DocumentId
        }).ToList();
    }
}

public class GetAllDocumentTypesQueryHandler : IRequestHandler<GetAllDocumentTypesQuery, List<DocumentTypeDto>>
{
    private readonly IDocumentTypeRepository _repository;
    public GetAllDocumentTypesQueryHandler(IDocumentTypeRepository repository) => _repository = repository;

    public async Task<List<DocumentTypeDto>> Handle(GetAllDocumentTypesQuery request, CancellationToken cancellationToken)
    {
        var types = await _repository.GetAllAsync();
        return types.Select(t => new DocumentTypeDto
        {
            Id = t.Id,
            Name = t.Name,
            Code = t.Code,
            Description = t.Description,
            IsSystem = t.IsSystem
        }).ToList();
    }
}

public class GetDocumentTypeByIdQueryHandler : IRequestHandler<GetDocumentTypeByIdQuery, DocumentTypeDto?>
{
    private readonly IDocumentTypeRepository _repository;
    public GetDocumentTypeByIdQueryHandler(IDocumentTypeRepository repository) => _repository = repository;

    public async Task<DocumentTypeDto?> Handle(GetDocumentTypeByIdQuery request, CancellationToken cancellationToken)
    {
        var type = await _repository.GetByIdAsync(request.Id);
        if (type == null) return null;

        return new DocumentTypeDto
        {
            Id = type.Id,
            Name = type.Name,
            Code = type.Code,
            Description = type.Description,
            IsSystem = type.IsSystem
        };
    }
}

public class GetAllCategoriesQueryHandler : IRequestHandler<GetAllCategoriesQuery, List<CategoryDto>>
{
    private readonly ICategoryRepository _repository;
    public GetAllCategoriesQueryHandler(ICategoryRepository repository) => _repository = repository;

    public async Task<List<CategoryDto>> Handle(GetAllCategoriesQuery request, CancellationToken cancellationToken)
    {
        var categories = await _repository.GetRootCategoriesAsync();
        return categories.Select(c => new CategoryDto
        {
            Id = c.Id,
            Name = c.Name,
            Code = c.Code,
            Description = c.Description,
            ParentCategoryId = c.ParentCategoryId
        }).ToList();
    }
}

public class GetCategoryByIdQueryHandler : IRequestHandler<GetCategoryByIdQuery, CategoryDto?>
{
    private readonly ICategoryRepository _repository;
    public GetCategoryByIdQueryHandler(ICategoryRepository repository) => _repository = repository;

    public async Task<CategoryDto?> Handle(GetCategoryByIdQuery request, CancellationToken cancellationToken)
    {
        var category = await _repository.GetByIdAsync(request.Id);
        if (category == null) return null;

        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Code = category.Code,
            Description = category.Description,
            ParentCategoryId = category.ParentCategoryId
        };
    }
}

public class GetDocumentPermissionsQueryHandler : IRequestHandler<GetDocumentPermissionsQuery, List<DocumentPermissionDto>>
{
    private readonly IDocumentPermissionRepository _permissionRepository;
    private readonly IFolderPermissionRepository _folderPermissionRepository;
    private readonly IFolderRepository _folderRepository;
    private readonly IDocumentRepository _documentRepository;
    private readonly IUserRepository _userRepository;

    public GetDocumentPermissionsQueryHandler(
        IDocumentPermissionRepository permissionRepository,
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository,
        IDocumentRepository documentRepository,
        IUserRepository userRepository)
    {
        _permissionRepository = permissionRepository;
        _folderPermissionRepository = folderPermissionRepository;
        _folderRepository = folderRepository;
        _documentRepository = documentRepository;
        _userRepository = userRepository;
    }

    public async Task<List<DocumentPermissionDto>> Handle(GetDocumentPermissionsQuery request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdAsync(request.DocumentId);
        if (document == null) return new List<DocumentPermissionDto>();

        var users = (await _userRepository.GetAllAsync())
            .ToDictionary(u => u.Id, u => $"{u.LastName} {u.FirstName} ({u.UserName})");

        // Документ наследует права папки — возвращаем эффективные права цепочки папок
        if (document.InheritPermissions && document.FolderId.HasValue)
        {
            var foldersById = (await _folderRepository.GetAllAsync()).ToDictionary(f => f.Id);
            var parentByFolder = foldersById.ToDictionary(kv => kv.Key, kv => kv.Value.ParentId);
            var chain = CMDocumentRepository.Application.Services.PermissionInheritance.GetChain(
                document.FolderId.Value, parentByFolder);

            var folderPermissions = (await _folderPermissionRepository.GetByFolderIdsAsync(chain)).ToList();
            var permissionsByFolder = folderPermissions
                .GroupBy(p => p.FolderId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var effective = CMDocumentRepository.Application.Services.PermissionInheritance.ResolveForFolder(
                document.FolderId.Value, parentByFolder, permissionsByFolder);

            return effective.Select(kv => new DocumentPermissionDto
            {
                Id = Guid.Empty,
                DocumentId = document.Id,
                UserId = kv.Key,
                UserName = users.TryGetValue(kv.Key, out var name) ? name : "—",
                CanRead = kv.Value.CanRead,
                CanEdit = kv.Value.CanEdit,
                CanApprove = kv.Value.CanApprove,
                CanDelete = kv.Value.CanDelete,
                IsInherited = true,
                SourceFolderId = kv.Value.SourceFolderId,
                SourceFolderName = foldersById.TryGetValue(kv.Value.SourceFolderId, out var source)
                    ? source.Name : null
            }).ToList();
        }

        // Индивидуальные (кастомные) права документа
        var permissions = await _permissionRepository.GetByDocumentIdAsync(request.DocumentId);

        return permissions.Select(p => new DocumentPermissionDto
        {
            Id = p.Id,
            DocumentId = p.DocumentId,
            UserId = p.UserId,
            UserName = users.TryGetValue(p.UserId, out var name) ? name : "—",
            CanRead = p.CanRead,
            CanEdit = p.CanEdit,
            CanApprove = p.CanApprove,
            CanDelete = p.CanDelete,
            IsInherited = false
        }).ToList();
    }
}

public class GetFolderPermissionsQueryHandler : IRequestHandler<GetFolderPermissionsQuery, List<FolderPermissionDto>>
{
    private readonly IFolderRepository _folderRepository;
    private readonly IFolderPermissionRepository _folderPermissionRepository;
    private readonly IUserRepository _userRepository;

    public GetFolderPermissionsQueryHandler(
        IFolderRepository folderRepository,
        IFolderPermissionRepository folderPermissionRepository,
        IUserRepository userRepository)
    {
        _folderRepository = folderRepository;
        _folderPermissionRepository = folderPermissionRepository;
        _userRepository = userRepository;
    }

    public async Task<List<FolderPermissionDto>> Handle(GetFolderPermissionsQuery request, CancellationToken cancellationToken)
    {
        var folder = await _folderRepository.GetByIdAsync(request.FolderId);
        if (folder == null) return new List<FolderPermissionDto>();

        var foldersById = (await _folderRepository.GetAllAsync()).ToDictionary(f => f.Id);
        var parentByFolder = foldersById.ToDictionary(kv => kv.Key, kv => kv.Value.ParentId);
        var chain = CMDocumentRepository.Application.Services.PermissionInheritance.GetChain(
            request.FolderId, parentByFolder);

        var folderPermissions = (await _folderPermissionRepository.GetByFolderIdsAsync(chain)).ToList();
        var permissionsByFolder = folderPermissions
            .GroupBy(p => p.FolderId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var effective = CMDocumentRepository.Application.Services.PermissionInheritance.ResolveForFolder(
            request.FolderId, parentByFolder, permissionsByFolder);

        var users = (await _userRepository.GetAllAsync())
            .ToDictionary(u => u.Id, u => $"{u.LastName} {u.FirstName} ({u.UserName})");

        return effective.Select(kv => new FolderPermissionDto
        {
            Id = Guid.Empty,
            FolderId = request.FolderId,
            UserId = kv.Key,
            UserName = users.TryGetValue(kv.Key, out var name) ? name : "—",
            CanRead = kv.Value.CanRead,
            CanEdit = kv.Value.CanEdit,
            CanApprove = kv.Value.CanApprove,
            CanDelete = kv.Value.CanDelete,
            IsInherited = kv.Value.SourceFolderId != request.FolderId,
            SourceFolderId = kv.Value.SourceFolderId,
            SourceFolderName = foldersById.TryGetValue(kv.Value.SourceFolderId, out var source) ? source.Name : null
        }).ToList();
    }
}

public class GetMyPermissionsQueryHandler : IRequestHandler<GetMyPermissionsQuery, List<DocumentPermissionDto>>
{
    private readonly IDocumentPermissionRepository _permissionRepository;
    private readonly IUserRepository _userRepository;

    public GetMyPermissionsQueryHandler(IDocumentPermissionRepository permissionRepository, IUserRepository userRepository)
    {
        _permissionRepository = permissionRepository;
        _userRepository = userRepository;
    }

    public async Task<List<DocumentPermissionDto>> Handle(GetMyPermissionsQuery request, CancellationToken cancellationToken)
    {
        var permissions = await _permissionRepository.GetByUserIdAsync(request.UserId);

        var docOwners = new Dictionary<Guid, string>();
        foreach (var p in permissions)
        {
            if (!docOwners.ContainsKey(p.UserId))
            {
                var user = await _userRepository.GetByIdAsync(p.UserId);
                docOwners[p.UserId] = user != null ? $"{user.LastName} {user.FirstName} ({user.UserName})" : "—";
            }
        }

        return permissions.Select(p => new DocumentPermissionDto
        {
            Id = p.Id,
            DocumentId = p.DocumentId,
            UserId = p.UserId,
            UserName = docOwners.TryGetValue(p.UserId, out var name) ? name : "—",
            CanRead = p.CanRead,
            CanEdit = p.CanEdit,
            CanApprove = p.CanApprove,
            CanDelete = p.CanDelete
        }).ToList();
    }
}

public class GetAuditLogsQueryHandler : IRequestHandler<GetAuditLogsQuery, List<AuditLogDto>>
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUserRepository _userRepository;

    public GetAuditLogsQueryHandler(IAuditLogRepository auditLogRepository, IUserRepository userRepository)
    {
        _auditLogRepository = auditLogRepository;
        _userRepository = userRepository;
    }

    public async Task<List<AuditLogDto>> Handle(GetAuditLogsQuery request, CancellationToken cancellationToken)
    {
        IEnumerable<Domain.Entities.AuditLog> logs;

        if (request.UserId.HasValue)
        {
            logs = await _auditLogRepository.GetByUserIdAsync(request.UserId.Value);
        }
        else if (!string.IsNullOrEmpty(request.EntityType))
        {
            logs = await _auditLogRepository.GetByEntityTypeAsync(request.EntityType);
        }
        else if (request.FromDate.HasValue || request.ToDate.HasValue)
        {
            logs = await _auditLogRepository.GetByDateRangeAsync(
                request.FromDate ?? DateTime.MinValue,
                request.ToDate ?? DateTime.MaxValue);
        }
        else
        {
            logs = await _auditLogRepository.GetAllAsync();
        }

        var result = new List<AuditLogDto>();
        foreach (var log in logs.OrderByDescending(l => l.CreatedAt).Take(request.PageSize))
        {
            var user = await _userRepository.GetByIdAsync(log.UserId);
            result.Add(new AuditLogDto
            {
                Id = log.Id,
                UserId = log.UserId,
                UserName = user?.UserName ?? "—",
                Action = log.Action,
                EntityType = log.EntityType,
                EntityId = log.EntityId,
                OldValues = log.OldValues?.RootElement.ToString(),
                NewValues = log.NewValues?.RootElement.ToString(),
                CreatedAt = log.CreatedAt
            });
        }

        return result;
    }
}

public class GetGanttDataQueryHandler : IRequestHandler<GetGanttDataQuery, GanttDataDto>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ITaskRepository _taskRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IDocumentTypeRepository _documentTypeRepository;

    public GetGanttDataQueryHandler(
        IDocumentRepository documentRepository,
        ITaskRepository taskRepository,
        IUserRepository userRepository,
        ICategoryRepository categoryRepository,
        IDocumentTypeRepository documentTypeRepository)
    {
        _documentRepository = documentRepository;
        _taskRepository = taskRepository;
        _userRepository = userRepository;
        _categoryRepository = categoryRepository;
        _documentTypeRepository = documentTypeRepository;
    }

    public async Task<GanttDataDto> Handle(GetGanttDataQuery request, CancellationToken cancellationToken)
    {
        var items = new List<GanttItemDto>();
        var allUsers = await _userRepository.GetAllAsync();
        var allCategories = await _categoryRepository.GetAllAsync();
        var allDocTypes = await _documentTypeRepository.GetAllAsync();

        // --- Документы ---
        var docs = await _documentRepository.GetAllAsync();
        foreach (var doc in docs.Where(d => !d.IsDeleted && d.ValidFrom.HasValue && d.ValidUntil.HasValue))
        {
            var category = allCategories.FirstOrDefault(c => c.Id == doc.CategoryId);
            var docType = allDocTypes.FirstOrDefault(t => t.Id == doc.DocumentTypeId);
            var creator = allUsers.FirstOrDefault(u => u.Id == doc.CreatedBy);

            var progress = doc.Status switch
            {
                DocumentStatus.Active => 100,
                DocumentStatus.Approved => 100,
                DocumentStatus.Archived => 100,
                DocumentStatus.Draft => 0,
                DocumentStatus.Rejected => 0,
                _ => 50
            };

            var color = doc.Status switch
            {
                DocumentStatus.Active => "#10b981",
                DocumentStatus.Approved => "#3b82f6",
                DocumentStatus.Archived => "#6b7280",
                DocumentStatus.Draft => "#f59e0b",
                DocumentStatus.Rejected => "#ef4444",
                _ => "#8b5cf6"
            };

            items.Add(new GanttItemDto
            {
                Id = doc.Id,
                Name = doc.Title,
                Type = "document",
                Start = doc.ValidFrom!.Value,
                End = doc.ValidUntil!.Value,
                Progress = progress,
                Url = $"/Document/Details/{doc.Id}",
                Status = doc.Status.ToString(),
                Priority = doc.Status == DocumentStatus.Rejected ? "High" : "Medium",
                AssigneeName = creator != null ? $"{creator.LastName} {creator.FirstName}".Trim() : null,
                CategoryName = category?.Name,
                DocumentTypeName = docType?.Name,
                Group = category?.Name ?? "Без категории",
                Color = color,
                Description = doc.Description
            });
        }

        // --- Задачи ---
        var tasks = await _taskRepository.GetAllAsync();
        var taskDict = new Dictionary<Guid, GanttItemDto>();

        foreach (var task in tasks)
        {
            var start = task.CreatedAt;
            var end = task.DueDate.HasValue ? task.DueDate.Value : start.AddDays(7);
            if (end <= start) end = start.AddDays(1);

            var assignee = allUsers.FirstOrDefault(u => u.Id == task.AssigneeId);
            var progress = task.Status switch
            {
                AppTaskStatus.Done => 100,
                AppTaskStatus.Review => 75,
                AppTaskStatus.InProgress => 50,
                AppTaskStatus.Backlog => 0,
                _ => 0
            };

            var color = task.Priority switch
            {
                TaskPriority.Critical => "#ef4444",
                TaskPriority.High => "#f97316",
                TaskPriority.Medium => "#3b82f6",
                TaskPriority.Low => "#10b981",
                _ => "#6b7280"
            };

            var item = new GanttItemDto
            {
                Id = task.Id,
                Name = task.Title,
                Type = "task",
                Start = start,
                End = end,
                Progress = progress,
                Url = $"/Task/Details/{task.Id}",
                Status = task.Status.ToString(),
                Priority = task.Priority.ToString(),
                AssigneeName = assignee != null ? $"{assignee.LastName} {assignee.FirstName}".Trim() : null,
                Group = "Задачи",
                Color = color,
                Description = task.Description,
                ParentTaskId = null
            };

            taskDict[task.Id] = item;
            items.Add(item);
        }

        // --- Зависимости задач ---
        var dependencies = new List<GanttDependencyDto>();
        // Пока зависимости не реализованы на уровне сущности,
        // но структура DTO готова для будущего добавления ParentTaskId в AppTask

        // --- Группировка ---
        var groups = items.Select(i => i.Group ?? "Без группы").Where(g => !string.IsNullOrEmpty(g)).Distinct().ToList();

        return new GanttDataDto
        {
            Items = items.OrderBy(i => i.Start).ToList(),
            Dependencies = dependencies,
            TodayDate = DateTime.Now.Date,
            ZoomLevel = "month",
            Groups = groups
        };
    }
}
