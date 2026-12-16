using CMDocumentRepository.Application.Commands;
using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Interfaces;
using MediatR;

namespace CMDocumentRepository.Application.Commands;

public class CreateOrganizationCommandHandler : IRequestHandler<CreateOrganizationCommand, OrganizationDto>
{
    private readonly IOrganizationRepository _repository;

    public CreateOrganizationCommandHandler(IOrganizationRepository repository)
    {
        _repository = repository;
    }

    public async Task<OrganizationDto> Handle(CreateOrganizationCommand request, CancellationToken cancellationToken)
    {
        if (await _repository.ShortNameExistsAsync(request.ShortName))
            throw new InvalidOperationException("Организация с таким кратким названием уже существует");

        var entity = new Organization
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            ShortName = request.ShortName,
            Description = request.Description,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(entity);

        return new OrganizationDto
        {
            Id = entity.Id,
            Name = entity.Name,
            ShortName = entity.ShortName,
            Description = entity.Description,
            IsActive = entity.IsActive
        };
    }
}

public class UpdateOrganizationCommandHandler : IRequestHandler<UpdateOrganizationCommand, OrganizationDto>
{
    private readonly IOrganizationRepository _repository;

    public UpdateOrganizationCommandHandler(IOrganizationRepository repository)
    {
        _repository = repository;
    }

    public async Task<OrganizationDto> Handle(UpdateOrganizationCommand request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(request.Id)
            ?? throw new KeyNotFoundException("Организация не найдена");

        entity.Name = request.Name;
        entity.ShortName = request.ShortName;
        entity.Description = request.Description;
        entity.IsActive = request.IsActive;

        await _repository.UpdateAsync(entity);

        return new OrganizationDto
        {
            Id = entity.Id,
            Name = entity.Name,
            ShortName = entity.ShortName,
            Description = entity.Description,
            IsActive = entity.IsActive
        };
    }
}

public class DeleteOrganizationCommandHandler : IRequestHandler<DeleteOrganizationCommand, bool>
{
    private readonly IOrganizationRepository _repository;

    public DeleteOrganizationCommandHandler(IOrganizationRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> Handle(DeleteOrganizationCommand request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(request.Id);
        if (entity == null) return false;

        await _repository.DeleteAsync(entity);
        return true;
    }
}

// ========================================
// Изделия
// ========================================

public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, ProductDto>
{
    private readonly IProductRepository _repository;
    private readonly IOrganizationRepository _organizationRepository;

    public CreateProductCommandHandler(IProductRepository repository, IOrganizationRepository organizationRepository)
    {
        _repository = repository;
        _organizationRepository = organizationRepository;
    }

    public async Task<ProductDto> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(request.OrganizationId)
            ?? throw new KeyNotFoundException("Организация не найдена");

        var entity = new Product
        {
            Id = Guid.NewGuid(),
            OrganizationId = request.OrganizationId,
            Name = request.Name,
            Designation = request.Designation,
            EquipmentType = request.EquipmentType,
            VersionNumberType = request.VersionNumberType,
            Appearance = request.Appearance,
            ImagePath = request.ImagePath,
            Description = request.Description,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(entity);

        return MapProduct(entity, organization.Name);
    }

    internal static ProductDto MapProduct(Product entity, string organizationName) => new()
    {
        Id = entity.Id,
        OrganizationId = entity.OrganizationId,
        OrganizationName = organizationName,
        Name = entity.Name,
        Designation = entity.Designation,
        EquipmentType = entity.EquipmentType,
        VersionNumberType = entity.VersionNumberType,
        Appearance = entity.Appearance,
        ImagePath = entity.ImagePath,
        Description = entity.Description,
        IsActive = entity.IsActive
    };
}

public class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, ProductDto>
{
    private readonly IProductRepository _repository;

    public UpdateProductCommandHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ProductDto> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(request.Id)
            ?? throw new KeyNotFoundException("Изделие не найдено");

        entity.Name = request.Name;
        entity.Designation = request.Designation;
        entity.EquipmentType = request.EquipmentType;
        entity.VersionNumberType = request.VersionNumberType;
        entity.Appearance = request.Appearance;
        entity.ImagePath = request.ImagePath;
        entity.Description = request.Description;
        entity.IsActive = request.IsActive;

        await _repository.UpdateAsync(entity);

        return CreateProductCommandHandler.MapProduct(entity, entity.Organization?.Name ?? string.Empty);
    }
}

public class DeleteProductCommandHandler : IRequestHandler<DeleteProductCommand, bool>
{
    private readonly IProductRepository _repository;

    public DeleteProductCommandHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(request.Id);
        if (entity == null) return false;

        await _repository.DeleteAsync(entity);
        return true;
    }
}

public class AddProductDocumentCommandHandler : IRequestHandler<AddProductDocumentCommand, bool>
{
    private readonly IProductRepository _repository;

    public AddProductDocumentCommandHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> Handle(AddProductDocumentCommand request, CancellationToken cancellationToken)
    {
        return await _repository.AddDocumentAsync(new ProductDocument
        {
            Id = Guid.NewGuid(),
            ProductId = request.ProductId,
            DocumentId = request.DocumentId,
            DocumentKind = request.DocumentKind,
            Note = request.Note,
            CreatedAt = DateTime.UtcNow
        });
    }
}

public class RemoveProductDocumentCommandHandler : IRequestHandler<RemoveProductDocumentCommand, bool>
{
    private readonly IProductRepository _repository;

    public RemoveProductDocumentCommandHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> Handle(RemoveProductDocumentCommand request, CancellationToken cancellationToken)
    {
        return await _repository.RemoveDocumentAsync(request.Id);
    }
}

public class AddProductCharacteristicCommandHandler : IRequestHandler<AddProductCharacteristicCommand, bool>
{
    private readonly IProductRepository _repository;

    public AddProductCharacteristicCommandHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> Handle(AddProductCharacteristicCommand request, CancellationToken cancellationToken)
    {
        return await _repository.AddCharacteristicAsync(new ProductCharacteristic
        {
            Id = Guid.NewGuid(),
            ProductId = request.ProductId,
            Name = request.Name,
            Value = request.Value,
            Unit = request.Unit,
            CreatedAt = DateTime.UtcNow
        });
    }
}

public class RemoveProductCharacteristicCommandHandler : IRequestHandler<RemoveProductCharacteristicCommand, bool>
{
    private readonly IProductRepository _repository;

    public RemoveProductCharacteristicCommandHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> Handle(RemoveProductCharacteristicCommand request, CancellationToken cancellationToken)
    {
        return await _repository.RemoveCharacteristicAsync(request.Id);
    }
}
