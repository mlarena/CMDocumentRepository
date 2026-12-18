using CMDocumentRepository.Application.Commands;
using CMDocumentRepository.Application.DTOs;
using CMDocumentRepository.Application.Queries;
using CMDocumentRepository.Domain.Enums;
using CMDocumentRepository.Domain.Interfaces;
using CMDocumentRepository.Infrastructure.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

using CMDocumentRepository.Presentation.Filters;

namespace CMDocumentRepository.Presentation.Controllers;

[Authorize]
[RequireOrganization]
public class DocumentController : Controller
{
    private readonly IMediator _mediator;
    private readonly IExportService _exportService;
    private readonly IFileService _fileService;

    public DocumentController(IMediator mediator, IExportService exportService, IFileService fileService)
    {
        _mediator = mediator;
        _exportService = exportService;
        _fileService = fileService;
    }

    public async Task<IActionResult> Index(DocumentStatus? status = null, Guid? categoryId = null, Guid? documentTypeId = null, string? keyword = null)
    {
        return await BuildExplorerView("Index", "All", null, status, categoryId, documentTypeId, keyword);
    }

    public async Task<IActionResult> MyDocuments(DocumentStatus? status = null, Guid? categoryId = null, Guid? documentTypeId = null, string? keyword = null)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return RedirectToAction("Login", "Account");

        return await BuildExplorerView("MyDocuments", "My", userId, status, categoryId, documentTypeId, keyword);
    }

    public async Task<IActionResult> ForApproval(DocumentStatus? status = null, Guid? categoryId = null, Guid? documentTypeId = null, string? keyword = null)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return RedirectToAction("Login", "Account");

        return await BuildExplorerView("ForApproval", "ForApproval", userId, status ?? DocumentStatus.PendingApproval, categoryId, documentTypeId, keyword);
    }

    public async Task<IActionResult> Trash(DocumentStatus? status = null, Guid? categoryId = null, Guid? documentTypeId = null, string? keyword = null)
    {
        return await BuildExplorerView("Trash", "Trash", null, status, categoryId, documentTypeId, keyword);
    }

    /// <summary>Проводник: дерево папок с документами внутри (документы отображаются сразу в папках)</summary>
    private async Task<IActionResult> BuildExplorerView(string listAction, string mode, Guid? userId, DocumentStatus? status, Guid? categoryId, Guid? documentTypeId, string? keyword)
    {
        var explorer = await _mediator.Send(new GetDocumentExplorerQuery
        {
            OrganizationId = Helpers.OrganizationContext.Get(HttpContext),
            UserId = userId,
            Mode = mode,
            Status = status,
            CategoryId = categoryId,
            DocumentTypeId = documentTypeId,
            Keyword = keyword
        });

        await SetupFilterViewBag(listAction, status, categoryId, documentTypeId, keyword);
        return View("Index", explorer);
    }

    /// <summary>Фильтрация и пагинация списка документов для общего представления Index</summary>
    private async Task<IActionResult> BuildFilteredView(
        List<DocumentDto> documents, string listAction, int page, int pageSize,
        DocumentStatus? status, Guid? categoryId, Guid? documentTypeId, string? keyword,
        Guid? folderId = null)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;

        IEnumerable<DocumentDto> filtered = documents;
        if (status.HasValue)
            filtered = filtered.Where(d => d.Status == status.Value);
        if (categoryId.HasValue)
            filtered = filtered.Where(d => d.CategoryId == categoryId.Value);
        if (documentTypeId.HasValue)
            filtered = filtered.Where(d => d.DocumentTypeId == documentTypeId.Value);
        if (folderId.HasValue)
            filtered = filtered.Where(d => d.FolderId == folderId.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            filtered = filtered.Where(d =>
                (d.Title?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (d.DocumentNumber?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (d.Description?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var list = filtered.ToList();
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var result = PagedResult<DocumentDto>.Create(items, list.Count, page, pageSize);

        await SetupFilterViewBag(listAction, status, categoryId, documentTypeId, keyword);
        return View("Index", result);
    }

    /// <summary>Заполнение ViewBag для фильтров (справочники + текущие значения + дерево папок)</summary>
    private async Task SetupFilterViewBag(string listAction, DocumentStatus? status, Guid? categoryId, Guid? documentTypeId, string? keyword, Guid? folderId = null)
    {
        ViewBag.DocumentTypes = await _mediator.Send(new GetAllDocumentTypesQuery());
        ViewBag.Categories = await _mediator.Send(new GetAllCategoriesQuery());
        ViewBag.CurrentStatus = status;
        ViewBag.CurrentCategoryId = categoryId;
        ViewBag.CurrentDocumentTypeId = documentTypeId;
        ViewBag.CurrentKeyword = keyword;
        ViewBag.ListAction = listAction;
        ViewBag.CurrentFolderId = folderId;

        var folderTree = await _mediator.Send(new GetFolderTreeQuery
        {
            OrganizationId = Helpers.OrganizationContext.Get(HttpContext)
        });
        ViewBag.FolderTree = folderTree;
        ViewBag.FolderOptions = FlattenFolders(folderTree);
    }

    /// <summary>Плоский список папок с уровнями вложенности (для select)</summary>
    private static List<FolderOptionDto> FlattenFolders(List<FolderDto> folders, int level = 0)
    {
        var options = new List<FolderOptionDto>();
        foreach (var folder in folders)
        {
            options.Add(new FolderOptionDto { Id = folder.Id, Name = folder.Name, Level = level });
            options.AddRange(FlattenFolders(folder.Children, level + 1));
        }
        return options;
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var document = await _mediator.Send(new GetDocumentByIdQuery { Id = id });
        if (document == null) return NotFound();

        var versions = await _mediator.Send(new GetDocumentVersionsQuery { DocumentId = id });
        ViewBag.Versions = versions;

        var metadata = await _mediator.Send(new GetDocumentMetadataQuery { DocumentId = id });
        ViewBag.Tags = metadata.Tags;

        var approvers = await _mediator.Send(new GetAvailableApproversQuery());
        ViewBag.Approvers = approvers;

        // Проверяем, является ли текущий пользователь согласующим
        var userId = GetUserId();
        bool isApprover = false;
        Guid? approvalId = null;
        string? rejectionComment = null;
        if (userId.HasValue && document.Status == DocumentStatus.PendingApproval)
        {
            var approvals = await _mediator.Send(new GetApprovalsByDocumentQuery { DocumentId = id });
            var pendingApproval = approvals.FirstOrDefault(a => a.ApproverId == userId.Value && a.Status == ApprovalStatus.Pending);
            if (pendingApproval != null)
            {
                isApprover = true;
                approvalId = pendingApproval.Id;
            }
        }
        else if (document.Status == DocumentStatus.Rejected)
        {
            // Получаем причину отклонения
            var approvals = await _mediator.Send(new GetApprovalsByDocumentQuery { DocumentId = id });
            var rejectedApproval = approvals.FirstOrDefault(a => a.Status == ApprovalStatus.Rejected);
            rejectionComment = rejectedApproval?.Comment;
        }
        ViewBag.IsApprover = isApprover;
        ViewBag.ApprovalId = approvalId;
        ViewBag.RejectionComment = rejectionComment;

        // Права доступа к документу (с учётом наследования от папки)
        var permissions = await _mediator.Send(new GetDocumentPermissionsQuery { DocumentId = id });
        ViewBag.Permissions = permissions;
        ViewBag.Users = await _mediator.Send(new GetAllUsersQuery());
        ViewBag.CanManagePermissions = User.IsInRole("SuperAdmin") || User.IsInRole("Admin")
            || (userId.HasValue && document.CreatedBy == userId.Value);

        // Наследование прав от папки
        var folder = document.FolderId.HasValue
            ? await _mediator.Send(new GetFolderByIdQuery { Id = document.FolderId.Value })
            : null;
        ViewBag.HasFolder = document.FolderId.HasValue;
        ViewBag.FolderName = folder?.Name;
        ViewBag.InheritPermissions = document.InheritPermissions && document.FolderId.HasValue;

        return View(document);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPermission(Guid id, Guid userId, bool canRead, bool canEdit, bool canApprove, bool canDelete)
    {
        try
        {
            await _mediator.Send(new SetDocumentPermissionCommand
            {
                DocumentId = id,
                UserId = userId,
                CanRead = canRead,
                CanEdit = canEdit,
                CanApprove = canApprove,
                CanDelete = canDelete
            });
            TempData["Success"] = "Права доступа обновлены";
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or FluentValidation.ValidationException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePermission(Guid id, Guid userId)
    {
        try
        {
            await _mediator.Send(new RemoveDocumentPermissionCommand
            {
                DocumentId = id,
                UserId = userId
            });
            TempData["Success"] = "Права доступа отозваны";
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or FluentValidation.ValidationException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Включить индивидуальные (кастомные) права документа (наследуемые права папки копируются)</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnableCustomPermissions(Guid id)
    {
        try
        {
            await _mediator.Send(new EnableCustomDocumentPermissionsCommand { DocumentId = id });
            TempData["Success"] = "Включены индивидуальные права документа";
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or FluentValidation.ValidationException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Вернуть документу наследование прав от папки</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPermissionsInheritance(Guid id)
    {
        try
        {
            await _mediator.Send(new ResetDocumentPermissionsInheritanceCommand { DocumentId = id });
            TempData["Success"] = "Документ снова наследует права папки";
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or FluentValidation.ValidationException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid? folderId = null)
    {
        ViewBag.DocumentTypes = await _mediator.Send(new GetAllDocumentTypesQuery());
        ViewBag.Categories = await _mediator.Send(new GetAllCategoriesQuery());
        ViewBag.FolderId = folderId;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateDocumentDto model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.DocumentTypes = await _mediator.Send(new GetAllDocumentTypesQuery());
            ViewBag.Categories = await _mediator.Send(new GetAllCategoriesQuery());
            return View(model);
        }

        var userId = GetUserId();
        if (!userId.HasValue) return RedirectToAction("Login", "Account");

        Stream? fileStream = null;
        var fileName = model.FileName;
        var uploadedFile = Request.Form.Files.GetFile("File");
        if (uploadedFile != null && uploadedFile.Length > 0)
        {
            fileStream = uploadedFile.OpenReadStream();
            fileName = uploadedFile.FileName;
        }

        var command = new CreateDocumentCommand
        {
            Title = model.Title,
            Description = model.Description,
            OrganizationId = Helpers.OrganizationContext.Get(HttpContext),
            FolderId = model.FolderId,
            CategoryId = model.CategoryId,
            DocumentTypeId = model.DocumentTypeId,
            ValidFrom = model.ValidFrom,
            ValidUntil = model.ValidUntil,
            File = fileStream,
            FileName = fileName,
            CreatedBy = userId.Value
        };

        var document = await _mediator.Send(command);
        return RedirectToAction(nameof(Details), new { id = document.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var document = await _mediator.Send(new GetDocumentByIdQuery { Id = id });
        if (document == null) return NotFound();

        ViewBag.DocumentTypes = await _mediator.Send(new GetAllDocumentTypesQuery());
        ViewBag.Categories = await _mediator.Send(new GetAllCategoriesQuery());

        var metadata = await _mediator.Send(new GetDocumentMetadataQuery { DocumentId = id });
        ViewBag.Tags = metadata.Tags;

        var model = new UpdateDocumentDto
        {
            Title = document.Title,
            Description = document.Description,
            CategoryId = document.CategoryId,
            DocumentTypeId = document.DocumentTypeId,
            ValidFrom = document.ValidFrom,
            ValidUntil = document.ValidUntil
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateDocumentDto model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.DocumentTypes = await _mediator.Send(new GetAllDocumentTypesQuery());
            ViewBag.Categories = await _mediator.Send(new GetAllCategoriesQuery());
            return View(model);
        }

        var userId = GetUserId();
        if (!userId.HasValue) return RedirectToAction("Login", "Account");

        Stream? fileStream = null;
        var fileName = model.FileName;
        var uploadedFile = Request.Form.Files.GetFile("File");
        if (uploadedFile != null && uploadedFile.Length > 0)
        {
            fileStream = uploadedFile.OpenReadStream();
            fileName = uploadedFile.FileName;
        }

        var command = new UpdateDocumentCommand
        {
            Id = id,
            Title = model.Title,
            Description = model.Description,
            CategoryId = model.CategoryId,
            DocumentTypeId = model.DocumentTypeId,
            ValidFrom = model.ValidFrom,
            ValidUntil = model.ValidUntil,
            File = fileStream,
            FileName = fileName,
            ChangeComment = model.ChangeComment,
            UpdatedBy = userId.Value,
            IsMajorVersion = model.IsMajorVersion
        };

        var document = await _mediator.Send(command);
        return RedirectToAction(nameof(Details), new { id = document.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return RedirectToAction("Login", "Account");

        await _mediator.Send(new DeleteDocumentCommand { Id = id, DeletedBy = userId.Value });
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(Guid id)
    {
        await _mediator.Send(new RestoreDocumentCommand { Id = id });
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(Guid id, DocumentStatus status)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return RedirectToAction("Login", "Account");

        await _mediator.Send(new SetDocumentStatusCommand
        {
            Id = id,
            Status = status,
            ApprovedBy = status == DocumentStatus.Approved ? userId.Value : null
        });

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateMetadata(Guid id, string[] metaValues)
    {
        // Метаданные — это теги: только значения, без ключей
        var tags = (metaValues ?? Array.Empty<string>())
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v.Trim())
            .ToList();

        await _mediator.Send(new UpdateDocumentMetadataCommand
        {
            DocumentId = id,
            Tags = tags
        });

        TempData["Success"] = "Метаданные сохранены";
        // Остаёмся на странице редактирования
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Download(Guid id)
    {
        var document = await _mediator.Send(new GetDocumentByIdQuery { Id = id });
        if (document == null || string.IsNullOrEmpty(document.FilePath))
            return NotFound();

        var stream = await _fileService.GetFileStreamAsync(document.FilePath);
        var storedFileName = Path.GetFileName(document.FilePath);
        // Убираем префикс GUID_, чтобы вернуть оригинальное имя файла
        var underscoreIdx = storedFileName.IndexOf('_');
        var downloadName = underscoreIdx >= 0 ? storedFileName[(underscoreIdx + 1)..] : storedFileName;

        return File(stream, "application/octet-stream", downloadName);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadVersion(Guid documentId, decimal versionNumber)
    {
        var versions = await _mediator.Send(new GetDocumentVersionsQuery { DocumentId = documentId });
        var version = versions.FirstOrDefault(v => v.VersionNumber == versionNumber);
        if (version == null || string.IsNullOrEmpty(version.FilePath))
            return NotFound();

        var stream = await _fileService.GetFileStreamAsync(version.FilePath);
        var storedFileName = Path.GetFileName(version.FilePath);
        // Убираем префикс vX_Y_ из имени файловой версии
        var underscoreIdx = storedFileName.IndexOf('_');
        var downloadName = underscoreIdx >= 0 ? storedFileName[(underscoreIdx + 1)..] : storedFileName;
        underscoreIdx = downloadName.IndexOf('_');
        if (underscoreIdx >= 0) downloadName = downloadName[(underscoreIdx + 1)..];

        return File(stream, "application/octet-stream", downloadName);
    }

    public async Task<IActionResult> Gantt()
    {
        var data = await _mediator.Send(new GetGanttDataQuery());
        return View(data);
    }

    public class UpdateDatesRequest
    {
        public Guid Id { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    [HttpPost]
    public async Task<IActionResult> UpdateDates([FromBody] UpdateDatesRequest request)
    {
        try
        {
            await _mediator.Send(new UpdateDocumentDatesCommand
            {
                Id = request.Id,
                ValidFrom = request.StartDate,
                ValidUntil = request.EndDate
            });
            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    public async Task<IActionResult> Export(DocumentStatus? status, Guid? categoryId, Guid? documentTypeId, string? keyword)
    {
        var result = await _mediator.Send(new GetPagedDocumentsQuery
        {
            PageNumber = 1,
            PageSize = 1000,
            Keyword = keyword,
            Status = status,
            CategoryId = categoryId,
            DocumentTypeId = documentTypeId
        });

        var excelBytes = _exportService.ExportDocumentsToExcel(result.Items);
        return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"documents_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    private Guid? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null ? Guid.Parse(claim.Value) : null;
    }
}
