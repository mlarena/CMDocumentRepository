using CMDocumentRepository.Domain.Common;

namespace CMDocumentRepository.Domain.Entities;

/// <summary>
/// Основная характеристика изделия (ключ-значение)
/// </summary>
public class ProductCharacteristic : BaseEntity
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    /// <summary>Единица измерения</summary>
    public string? Unit { get; set; }
    public int SortOrder { get; set; }

    public Product Product { get; set; } = null!;
}
