namespace CMDocumentRepository.Application.DTOs;

// ========================================
// Организации
// ========================================

public record OrganizationDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string ShortName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; }
}

public record CreateOrganizationDto
{
    public string Name { get; init; } = string.Empty;
    public string ShortName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}

// ========================================
// Изделия
// ========================================

public record ProductDto
{
    public Guid Id { get; init; }
    public Guid OrganizationId { get; init; }
    public string OrganizationName { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Designation { get; init; }
    public string? EquipmentType { get; init; }
    public string? VersionNumberType { get; init; }
    public string? Appearance { get; init; }
    public string? ImagePath { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; }
    public List<ProductCharacteristicDto> Characteristics { get; init; } = new();
    public List<ProductDocumentDto> Documents { get; init; } = new();
}

public record ProductCharacteristicDto
{
    public Guid Id { get; init; }
    public Guid ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Value { get; init; } = string.Empty;
    public string? Unit { get; init; }
    public int SortOrder { get; init; }
}

public record ProductDocumentDto
{
    public Guid Id { get; init; }
    public Guid ProductId { get; init; }
    public Guid DocumentId { get; init; }
    public string DocumentKind { get; init; } = string.Empty;
    public string? Note { get; init; }
    public string DocumentTitle { get; init; } = string.Empty;
    public string DocumentNumber { get; init; } = string.Empty;
}
