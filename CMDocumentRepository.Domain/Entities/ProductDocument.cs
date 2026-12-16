using CMDocumentRepository.Domain.Common;

namespace CMDocumentRepository.Domain.Entities;

/// <summary>
/// Разрешительный документ изделия (связь с уже загруженным документом)
/// </summary>
public class ProductDocument : BaseEntity
{
    public Guid ProductId { get; set; }
    public Guid DocumentId { get; set; }
    /// <summary>Вид разрешительного документа (сертификат, декларация, паспорт и т.д.)</summary>
    public string DocumentKind { get; set; } = string.Empty;
    /// <summary>Примечание</summary>
    public string? Note { get; set; }

    public Product Product { get; set; } = null!;
    public Document Document { get; set; } = null!;
}
