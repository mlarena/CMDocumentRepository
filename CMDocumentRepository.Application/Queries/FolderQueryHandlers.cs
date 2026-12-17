using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Application.Queries;
using CMDocumentRepository.Domain.Interfaces;
using MediatR;

namespace CMDocumentRepository.Application.Queries;

public class GetFolderTreeQueryHandler : IRequestHandler<GetFolderTreeQuery, List<FolderDto>>
{
    private readonly IFolderRepository _repository;

    public GetFolderTreeQueryHandler(IFolderRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<FolderDto>> Handle(GetFolderTreeQuery request, CancellationToken cancellationToken)
    {
        var roots = await _repository.GetTreeAsync(request.OrganizationId);
        return roots.Select(Map).ToList();
    }

    private static FolderDto Map(Domain.Entities.Folder folder)
    {
        return new FolderDto
        {
            Id = folder.Id,
            Name = folder.Name,
            ParentId = folder.ParentId,
            OrganizationId = folder.OrganizationId,
            Children = folder.Children
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(Map)
                .ToList()
        };
    }
}
