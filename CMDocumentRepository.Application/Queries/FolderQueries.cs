using CMDocumentRepository.Application.DTOs;
using MediatR;

namespace CMDocumentRepository.Application.Queries;

/// <summary>Дерево папок организации (вложенные Children)</summary>
public record GetFolderTreeQuery : IRequest<List<FolderDto>>
{
    public Guid? OrganizationId { get; init; }
}

/// <summary>Папка по идентификатору</summary>
public record GetFolderByIdQuery : IRequest<FolderDto?>
{
    public Guid Id { get; init; }
}
