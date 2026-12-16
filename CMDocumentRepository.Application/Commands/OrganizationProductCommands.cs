using CMDocumentRepository.Application.DTOs;
using MediatR;

namespace CMDocumentRepository.Application.Commands;

// ========================================
// Организации
// ========================================

public record CreateOrganizationCommand : IRequest<OrganizationDto>
{
    public string Name { get; init; } = string.Empty;
    public string ShortName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}

public record UpdateOrganizationCommand : IRequest<OrganizationDto>
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string ShortName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}

public record DeleteOrganizationCommand : IRequest<bool>
{
    public Guid Id { get; init; }
}

// ========================================
// Изделия
// ========================================

public record CreateProductCommand : IRequest<ProductDto>
{
    public Guid OrganizationId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Designation { get; init; }
    public string? EquipmentType { get; init; }
    public string? VersionNumberType { get; init; }
    public string? Appearance { get; init; }
    public string? ImagePath { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}

public record UpdateProductCommand : IRequest<ProductDto>
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Designation { get; init; }
    public string? EquipmentType { get; init; }
    public string? VersionNumberType { get; init; }
    public string? Appearance { get; init; }
    public string? ImagePath { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}

public record DeleteProductCommand : IRequest<bool>
{
    public Guid Id { get; init; }
}

public record AddProductDocumentCommand : IRequest<bool>
{
    public Guid ProductId { get; init; }
    public Guid DocumentId { get; init; }
    public string DocumentKind { get; init; } = string.Empty;
    public string? Note { get; init; }
}

public record RemoveProductDocumentCommand : IRequest<bool>
{
    public Guid Id { get; init; }
}

public record AddProductCharacteristicCommand : IRequest<bool>
{
    public Guid ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Value { get; init; } = string.Empty;
    public string? Unit { get; init; }
}

public record RemoveProductCharacteristicCommand : IRequest<bool>
{
    public Guid Id { get; init; }
}
