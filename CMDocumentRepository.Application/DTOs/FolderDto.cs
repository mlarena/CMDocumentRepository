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
    public string DisplayName => (Level > 0 ? new string(' ', Level * 3) : string.Empty) + Name;
}

/// <summary>Узел проводника: папка с документами и подпапками</summary>
public record ExplorerNodeDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public Guid? ParentId { get; init; }
    public int Level { get; init; }
    /// <summary>Путь идентификаторов папок от корня (через «/») — для сворачивания дерева</summary>
    public string Path { get; init; } = string.Empty;
    /// <summary>Эффективные права доступа к папке (колонка «Доступы»)</summary>
    public List<DocumentPermissionDto> Permissions { get; set; } = new();
    public List<DocumentDto> Documents { get; init; } = new();
    public List<ExplorerNodeDto> Children { get; init; } = new();
}

/// <summary>Проводник: дерево папок + документы в корне</summary>
public record DocumentExplorerDto
{
    public List<ExplorerNodeDto> Folders { get; init; } = new();
    public List<DocumentDto> RootDocuments { get; init; } = new();
    public int TotalDocumentCount { get; init; }
}
