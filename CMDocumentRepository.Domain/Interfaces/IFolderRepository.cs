using CMDocumentRepository.Domain.Entities;

namespace CMDocumentRepository.Domain.Interfaces;

public interface IFolderRepository : IRepository<Folder>
{
    /// <summary>Все папки организации с построенным деревом вложенности (Children заполнены)</summary>
    Task<List<Folder>> GetTreeAsync(Guid? organizationId);

    /// <summary>Папка с загруженными дочерними папками</summary>
    Task<Folder?> GetWithChildrenAsync(Guid id);

    /// <summary>Существует ли папка с таким именем среди дочерних для указанного родителя</summary>
    Task<bool> NameExistsAsync(Guid? parentId, string name, Guid? excludeFolderId = null);

    /// <summary>Переместить документы в указанную папку (или в корень при folderId = null)</summary>
    Task<int> MoveDocumentsAsync(IEnumerable<Guid> documentIds, Guid? targetFolderId);
}
