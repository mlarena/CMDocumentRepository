using CMDocumentRepository.Application.DTOs;
using MediatR;

namespace CMDocumentRepository.Application.Queries;

/// <summary>Дерево папок организации (вложенные Children)</summary>
public record GetFolderTreeQuery : IRequest<List<FolderDto>>
{
    public Guid? OrganizationId { get; init; }
}
