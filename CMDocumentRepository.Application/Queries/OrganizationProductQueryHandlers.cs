using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Application.Queries;
using CMDocumentRepository.Domain.Interfaces;
using MediatR;

namespace CMDocumentRepository.Application.Queries;

public class GetAllOrganizationsQueryHandler : IRequestHandler<GetAllOrganizationsQuery, List<OrganizationDto>>
{
    private readonly IOrganizationRepository _repository;

    public GetAllOrganizationsQueryHandler(IOrganizationRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<OrganizationDto>> Handle(GetAllOrganizationsQuery request, CancellationToken cancellationToken)
    {
        var organizations = await _repository.GetAllAsync();
        return organizations
            .OrderBy(o => o.Name)
            .Select(o => new OrganizationDto
            {
                Id = o.Id,
                Name = o.Name,
                ShortName = o.ShortName,
                Description = o.Description,
                IsActive = o.IsActive
            })
            .ToList();
    }
}

public class GetOrganizationByIdQueryHandler : IRequestHandler<GetOrganizationByIdQuery, OrganizationDto?>
{
    private readonly IOrganizationRepository _repository;

    public GetOrganizationByIdQueryHandler(IOrganizationRepository repository)
    {
        _repository = repository;
    }

    public async Task<OrganizationDto?> Handle(GetOrganizationByIdQuery request, CancellationToken cancellationToken)
    {
        var o = await _repository.GetByIdAsync(request.Id);
        if (o == null) return null;

        return new OrganizationDto
        {
            Id = o.Id,
            Name = o.Name,
            ShortName = o.ShortName,
            Description = o.Description,
            IsActive = o.IsActive
        };
    }
}

public class GetAllProductsQueryHandler : IRequestHandler<GetAllProductsQuery, List<ProductDto>>
{
    private readonly IProductRepository _repository;
    private readonly IOrganizationRepository _organizationRepository;

    public GetAllProductsQueryHandler(IProductRepository repository, IOrganizationRepository organizationRepository)
    {
        _repository = repository;
        _organizationRepository = organizationRepository;
    }

    public async Task<List<ProductDto>> Handle(GetAllProductsQuery request, CancellationToken cancellationToken)
    {
        var products = request.OrganizationId.HasValue
            ? await _repository.GetByOrganizationAsync(request.OrganizationId.Value)
            : await _repository.GetAllAsync();

        var organizations = (await _organizationRepository.GetAllAsync()).ToDictionary(o => o.Id, o => o.Name);

        return products
            .OrderBy(p => p.Name)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                OrganizationId = p.OrganizationId,
                OrganizationName = organizations.TryGetValue(p.OrganizationId, out var orgName) ? orgName : "—",
                Name = p.Name,
                Designation = p.Designation,
                EquipmentType = p.EquipmentType,
                VersionNumberType = p.VersionNumberType,
                Appearance = p.Appearance,
                ImagePath = p.ImagePath,
                Description = p.Description,
                IsActive = p.IsActive
            })
            .ToList();
    }
}

public class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductDto?>
{
    private readonly IProductRepository _repository;

    public GetProductByIdQueryHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ProductDto?> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var p = await _repository.GetWithDetailsAsync(request.Id);
        if (p == null) return null;

        return new ProductDto
        {
            Id = p.Id,
            OrganizationId = p.OrganizationId,
            OrganizationName = p.Organization?.Name ?? "—",
            Name = p.Name,
            Designation = p.Designation,
            EquipmentType = p.EquipmentType,
            VersionNumberType = p.VersionNumberType,
            Appearance = p.Appearance,
            ImagePath = p.ImagePath,
            Description = p.Description,
            IsActive = p.IsActive,
            Characteristics = p.Characteristics
                .OrderBy(c => c.SortOrder)
                .Select(c => new ProductCharacteristicDto
                {
                    Id = c.Id,
                    ProductId = c.ProductId,
                    Name = c.Name,
                    Value = c.Value,
                    Unit = c.Unit,
                    SortOrder = c.SortOrder
                })
                .ToList(),
            Documents = p.Documents
                .Select(pd => new ProductDocumentDto
                {
                    Id = pd.Id,
                    ProductId = pd.ProductId,
                    DocumentId = pd.DocumentId,
                    DocumentKind = pd.DocumentKind,
                    Note = pd.Note,
                    DocumentTitle = pd.Document?.Title ?? "—",
                    DocumentNumber = pd.Document?.DocumentNumber ?? "—"
                })
                .ToList()
        };
    }
}
