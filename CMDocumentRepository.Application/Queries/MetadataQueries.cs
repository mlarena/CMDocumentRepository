using CMDocumentRepository.Application.DTOs;
using MediatR;

namespace CMDocumentRepository.Application.Queries;

public record GetDocumentMetadataQuery : IRequest<DocumentMetadataDto>
{
    public Guid DocumentId { get; init; }
}

public record UpdateDocumentMetadataCommand : IRequest<bool>
{
    public Guid DocumentId { get; init; }
    /// <summary>Теги документа (только значения, без ключей).</summary>
    public List<string> Tags { get; init; } = new();
}
