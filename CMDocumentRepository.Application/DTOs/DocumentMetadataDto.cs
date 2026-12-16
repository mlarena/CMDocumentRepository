namespace CMDocumentRepository.Application.DTOs;

public record DocumentMetadataDto
{
    public Guid Id { get; init; }
    /// <summary>Теги документа (только значения, без ключей).</summary>
    public List<string> Tags { get; init; } = new();
}