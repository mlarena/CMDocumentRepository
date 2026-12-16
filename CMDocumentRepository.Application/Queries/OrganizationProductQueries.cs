using CMDocumentRepository.Application.DTOs;
using MediatR;

namespace CMDocumentRepository.Application.Queries;

// ========================================
// Организации
// ========================================

public record GetAllOrganizationsQuery : IRequest<List<OrganizationDto>> { }

public record GetOrganizationByIdQuery : IRequest<OrganizationDto?>
{
    public Guid Id { get; init; }
}

// ========================================
// Изделия
// ========================================

public record GetAllProductsQuery : IRequest<List<ProductDto>>
{
    public Guid? OrganizationId { get; init; }
}

public record GetProductByIdQuery : IRequest<ProductDto?>
{
    public Guid Id { get; init; }
}
