using CMDocumentRepository.Domain.Common;

namespace CMDocumentRepository.Domain.Entities;

/// <summary>
/// Изготавливаемое изделие (справочник изделий организации)
/// </summary>
public class Product : BaseEntity
{
    public Guid OrganizationId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Обозначение / артикул изделия</summary>
    public string? Designation { get; set; }
    /// <summary>Тип оборудования</summary>
    public string? EquipmentType { get; set; }
    /// <summary>Тип номера версии (схема версионирования, напр. "1.0", "R2", "2024.3")</summary>
    public string? VersionNumberType { get; set; }
    /// <summary>Внешний вид (описание)</summary>
    public string? Appearance { get; set; }
    /// <summary>Изображение внешнего вида (путь к файлу)</summary>
    public string? ImagePath { get; set; }
    /// <summary>Краткое описание</summary>
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public Organization Organization { get; set; } = null!;
    public ICollection<ProductCharacteristic> Characteristics { get; set; } = new List<ProductCharacteristic>();
    public ICollection<ProductDocument> Documents { get; set; } = new List<ProductDocument>();
}
