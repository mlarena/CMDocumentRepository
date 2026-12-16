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

        var tags = new List<string>();
        if (document.Metadata != null)
        {
            var root = document.Metadata.RootElement;
            if (root.ValueKind == JsonValueKind.Array)
            {
                // Новый формат: массив тегов (только значения)
                foreach (var item in root.EnumerateArray())
                {
                    var value = item.ValueKind == JsonValueKind.String ? item.GetString() : item.GetRawText();
                    if (!string.IsNullOrWhiteSpace(value)) tags.Add(value!);
                }
            }
            else if (root.ValueKind == JsonValueKind.Object)
            {
                // Старый формат: пары ключ-значение — берём значения
                foreach (var prop in root.EnumerateObject())
                {
                    var value = prop.Value.ValueKind == JsonValueKind.String
                        ? prop.Value.GetString()
                        : prop.Value.GetRawText();
                    if (!string.IsNullOrWhiteSpace(value)) tags.Add(value!);
                }
            }
        }

        return new DocumentMetadataDto
        {
            Id = document.Id,
            Tags = tags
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

        // Метаданные хранятся как теги: только значения, без ключей
        var tags = request.Tags
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct()
            .ToList();

        document.Metadata = tags.Count > 0
            ? JsonDocument.Parse(JsonSerializer.Serialize(tags))
            : null;

        await _documentRepository.UpdateAsync(document);
        return true;
    }
}
