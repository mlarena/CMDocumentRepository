using System.Text.Json;
using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Application.Queries;
using CMDocumentRepository.Domain.Interfaces;
using MediatR;

namespace CMDocumentRepository.Application.Commands;

/// <summary>
/// Обработчики чтения и обновления метаданных документа (JSONB).
/// </summary>
public class GetDocumentMetadataQueryHandler : IRequestHandler<GetDocumentMetadataQuery, DocumentMetadataDto>
{
    private readonly IDocumentRepository _documentRepository;

    public GetDocumentMetadataQueryHandler(IDocumentRepository documentRepository)
    {
        _documentRepository = documentRepository;
    }

    public async Task<DocumentMetadataDto> Handle(GetDocumentMetadataQuery request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdAsync(request.DocumentId)
            ?? throw new KeyNotFoundException("Документ не найден");

        var metadata = new Dictionary<string, string?>();
        if (document.Metadata != null)
        {
            foreach (var prop in document.Metadata.RootElement.EnumerateObject())
            {
                metadata[prop.Name] = prop.Value.ValueKind == JsonValueKind.String
                    ? prop.Value.GetString()
                    : prop.Value.GetRawText();
            }
        }

        return new DocumentMetadataDto
        {
            Id = document.Id,
            Metadata = metadata
        };
    }
}

public class UpdateDocumentMetadataCommandHandler : IRequestHandler<UpdateDocumentMetadataCommand, bool>
{
    private readonly IDocumentRepository _documentRepository;

    public UpdateDocumentMetadataCommandHandler(IDocumentRepository documentRepository)
    {
        _documentRepository = documentRepository;
    }

    public async Task<bool> Handle(UpdateDocumentMetadataCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdAsync(request.DocumentId)
            ?? throw new KeyNotFoundException("Документ не найден");

        var metadata = request.Metadata
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Key))
            .ToDictionary(kv => kv.Key.Trim(), kv => kv.Value);

        document.Metadata = metadata.Count > 0
            ? JsonDocument.Parse(JsonSerializer.Serialize(metadata))
            : null;

        await _documentRepository.UpdateAsync(document);
        return true;
    }
}
