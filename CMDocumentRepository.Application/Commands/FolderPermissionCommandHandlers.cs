using CMDocumentRepository.Application.Services;
using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Interfaces;
using MediatR;

namespace CMDocumentRepository.Application.Commands;

public class SetFolderPermissionCommandHandler : IRequestHandler<SetFolderPermissionCommand, bool>
{
    private readonly IFolderPermissionRepository _folderPermissionRepository;
    private readonly IFolderRepository _folderRepository;
    private readonly IUserRepository _userRepository;

    public SetFolderPermissionCommandHandler(
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository,
        IUserRepository userRepository)
    {
        _folderPermissionRepository = folderPermissionRepository;
        _folderRepository = folderRepository;
        _userRepository = userRepository;
    }

    public async Task<bool> Handle(SetFolderPermissionCommand request, CancellationToken cancellationToken)
    {
        _ = await _folderRepository.GetByIdAsync(request.FolderId)
            ?? throw new KeyNotFoundException("Папка не найдена");

        _ = await _userRepository.GetByIdAsync(request.UserId)
            ?? throw new KeyNotFoundException("Пользователь не найден");

        var existing = await _folderPermissionRepository.GetByFolderAndUserAsync(request.FolderId, request.UserId);

        if (existing != null)
        {
            existing.CanRead = request.CanRead;
            existing.CanEdit = request.CanEdit;
            existing.CanApprove = request.CanApprove;
            existing.CanDelete = request.CanDelete;
            await _folderPermissionRepository.UpdateAsync(existing);
        }
        else
        {
            await _folderPermissionRepository.AddAsync(new FolderPermission
            {
                Id = Guid.NewGuid(),
                FolderId = request.FolderId,
                UserId = request.UserId,
                CanRead = request.CanRead,
                CanEdit = request.CanEdit,
                CanApprove = request.CanApprove,
                CanDelete = request.CanDelete,
                CreatedAt = DateTime.UtcNow
            });
        }

        return true;
    }
}

public class RemoveFolderPermissionCommandHandler : IRequestHandler<RemoveFolderPermissionCommand, bool>
{
    private readonly IFolderPermissionRepository _folderPermissionRepository;

    public RemoveFolderPermissionCommandHandler(IFolderPermissionRepository folderPermissionRepository)
    {
        _folderPermissionRepository = folderPermissionRepository;
    }

    public async Task<bool> Handle(RemoveFolderPermissionCommand request, CancellationToken cancellationToken)
    {
        var permission = await _folderPermissionRepository.GetByFolderAndUserAsync(request.FolderId, request.UserId);
        if (permission == null) return false;

        await _folderPermissionRepository.DeleteAsync(permission);
        return true;
    }
}

public class EnableCustomDocumentPermissionsCommandHandler : IRequestHandler<EnableCustomDocumentPermissionsCommand, bool>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IDocumentPermissionRepository _permissionRepository;
    private readonly IFolderPermissionRepository _folderPermissionRepository;
    private readonly IFolderRepository _folderRepository;

    public EnableCustomDocumentPermissionsCommandHandler(
        IDocumentRepository documentRepository,
        IDocumentPermissionRepository permissionRepository,
        IFolderPermissionRepository folderPermissionRepository,
        IFolderRepository folderRepository)
    {
        _documentRepository = documentRepository;
        _permissionRepository = permissionRepository;
        _folderPermissionRepository = folderPermissionRepository;
        _folderRepository = folderRepository;
    }

    public async Task<bool> Handle(EnableCustomDocumentPermissionsCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdAsync(request.DocumentId)
            ?? throw new KeyNotFoundException("Документ не найден");

        if (!document.FolderId.HasValue)
            throw new InvalidOperationException("Документ находится вне папки — наследование прав недоступно");

        if (!document.InheritPermissions)
            return true;

        // Копируем унаследованные права папки в индивидуальные права документа
        await DocumentPermissionMaterializer.MaterializeAsync(
            document, _permissionRepository, _folderPermissionRepository, _folderRepository);
        await _documentRepository.UpdateAsync(document);

        return true;
    }
}

public class ResetDocumentPermissionsInheritanceCommandHandler : IRequestHandler<ResetDocumentPermissionsInheritanceCommand, bool>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IDocumentPermissionRepository _permissionRepository;

    public ResetDocumentPermissionsInheritanceCommandHandler(
        IDocumentRepository documentRepository,
        IDocumentPermissionRepository permissionRepository)
    {
        _documentRepository = documentRepository;
        _permissionRepository = permissionRepository;
    }

    public async Task<bool> Handle(ResetDocumentPermissionsInheritanceCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdAsync(request.DocumentId)
            ?? throw new KeyNotFoundException("Документ не найден");

        if (!document.FolderId.HasValue)
            throw new InvalidOperationException("Документ находится вне папки — наследование прав недоступно");

        // Удаляем индивидуальные права — документ снова наследует права папки
        var existing = (await _permissionRepository.GetByDocumentIdAsync(document.Id)).ToList();
        foreach (var permission in existing)
        {
            await _permissionRepository.DeleteAsync(permission);
        }

        document.InheritPermissions = true;
        await _documentRepository.UpdateAsync(document);

        return true;
    }
}
