namespace CMDocumentRepository.Application.DTOs;

/// <summary>
/// Папка (каталог) документов. Поддерживает вложенность (Children образуют дерево).
/// </summary>
public record FolderDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public Guid? ParentId { get; init; }
    public Guid? OrganizationId { get; init; }
    public List<FolderDto> Children { get; init; } = new();
}

/// <summary>Папка для выпадающих списков (с отступом по уровню вложенности)</summary>
public record FolderOptionDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int Level { get; init; }
    /// <summary>Название с отступом для отображения в select</summary>
    public string DisplayName => (Level > 0 ? new string(' ', Level * 3) : string.Empty) + Name;
}
