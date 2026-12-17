using CMDocumentRepository.Application.Commands;
using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Interfaces;
using MediatR;

namespace CMDocumentRepository.Application.Commands;

public class CreateFolderCommandHandler : IRequestHandler<CreateFolderCommand, FolderDto>
{
    private readonly IFolderRepository _repository;

    public CreateFolderCommandHandler(IFolderRepository repository)
    {
        _repository = repository;
    }

    public async Task<FolderDto> Handle(CreateFolderCommand request, CancellationToken cancellationToken)
    {
        if (request.ParentId.HasValue && !await _repository.ExistsAsync(request.ParentId.Value))
            throw new KeyNotFoundException("Родительская папка не найдена");

        if (await _repository.NameExistsAsync(request.ParentId, request.Name))
            throw new InvalidOperationException("Папка с таким названием уже существует");

        var entity = new Folder
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            ParentId = request.ParentId,
            OrganizationId = request.OrganizationId,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(entity);

        return new FolderDto
        {
            Id = entity.Id,
            Name = entity.Name,
            ParentId = entity.ParentId,
            OrganizationId = entity.OrganizationId
        };
    }
}

public class RenameFolderCommandHandler : IRequestHandler<RenameFolderCommand, FolderDto>
{
    private readonly IFolderRepository _repository;

    public RenameFolderCommandHandler(IFolderRepository repository)
    {
        _repository = repository;
    }

    public async Task<FolderDto> Handle(RenameFolderCommand request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(request.Id)
            ?? throw new KeyNotFoundException("Папка не найдена");

        if (await _repository.NameExistsAsync(entity.ParentId, request.Name, entity.Id))
            throw new InvalidOperationException("Папка с таким названием уже существует");

        entity.Name = request.Name;
        await _repository.UpdateAsync(entity);

        return new FolderDto
        {
            Id = entity.Id,
            Name = entity.Name,
            ParentId = entity.ParentId,
            OrganizationId = entity.OrganizationId
        };
    }
}

public class DeleteFolderCommandHandler : IRequestHandler<DeleteFolderCommand, bool>
{
    private readonly IFolderRepository _repository;

    public DeleteFolderCommandHandler(IFolderRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> Handle(DeleteFolderCommand request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetWithChildrenAsync(request.Id)
            ?? throw new KeyNotFoundException("Папка не найдена");

        // Документы и подпапки перемещаются в родительскую папку удаляемой (или в корень)
        await _repository.MoveDocumentsAsync(
            entity.Documents.Select(d => d.Id), entity.ParentId);

        foreach (var child in entity.Children)
        {
            child.ParentId = entity.ParentId;
            await _repository.UpdateAsync(child);
        }

        await _repository.DeleteAsync(entity);
        return true;
    }
}

public class MoveDocumentsToFolderCommandHandler : IRequestHandler<MoveDocumentsToFolderCommand, int>
{
    private readonly IFolderRepository _folderRepository;
    private readonly IDocumentRepository _documentRepository;

    public MoveDocumentsToFolderCommandHandler(IFolderRepository folderRepository, IDocumentRepository documentRepository)
    {
        _folderRepository = folderRepository;
        _documentRepository = documentRepository;
    }

    public async Task<int> Handle(MoveDocumentsToFolderCommand request, CancellationToken cancellationToken)
    {
        if (request.DocumentIds.Count == 0)
            throw new InvalidOperationException("Не выбраны документы для перемещения");

        if (request.TargetFolderId.HasValue && !await _folderRepository.ExistsAsync(request.TargetFolderId.Value))
            throw new KeyNotFoundException("Целевая папка не найдена");

        return await _folderRepository.MoveDocumentsAsync(request.DocumentIds, request.TargetFolderId);
    }
}
