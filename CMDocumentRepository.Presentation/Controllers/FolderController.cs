using CMDocumentRepository.Application.Commands;
using CMDocumentRepository.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using CMDocumentRepository.Presentation.Filters;

namespace CMDocumentRepository.Presentation.Controllers;

/// <summary>
/// Управление папками (каталогами) документов: создание, переименование,
/// удаление и перемещение документов между папками.
/// </summary>
[Authorize]
[RequireOrganization]
public class FolderController : Controller
{
    private readonly IMediator _mediator;

    public FolderController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, Guid? parentId, string? returnUrl)
    {
        try
        {
            await _mediator.Send(new CreateFolderCommand
            {
                Name = name,
                ParentId = parentId,
                OrganizationId = Helpers.OrganizationContext.Get(HttpContext)
            });
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or FluentValidation.ValidationException)
        {
            TempData["Error"] = ex.Message;
        }
        return SafeRedirect(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(Guid id, string name, string? returnUrl)
    {
        try
        {
            await _mediator.Send(new RenameFolderCommand { Id = id, Name = name });
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or FluentValidation.ValidationException)
        {
            TempData["Error"] = ex.Message;
        }
        return SafeRedirect(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, string? returnUrl)
    {
        try
        {
            await _mediator.Send(new DeleteFolderCommand { Id = id });
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or FluentValidation.ValidationException)
        {
            TempData["Error"] = ex.Message;
        }
        return SafeRedirect(returnUrl);
    }

    /// <summary>Перемещение документов между папками (версии документов сохраняются)</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveDocuments(List<Guid> documentIds, Guid? targetFolderId, string? returnUrl)
    {
        var isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";
        try
        {
            var moved = await _mediator.Send(new MoveDocumentsToFolderCommand
            {
                DocumentIds = documentIds ?? new List<Guid>(),
                TargetFolderId = targetFolderId
            });
            TempData["Success"] = $"Перемещено документов: {moved}";
            if (isAjax)
                return Json(new { ok = true, moved });
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or FluentValidation.ValidationException)
        {
            TempData["Error"] = ex.Message;
            if (isAjax)
                return Json(new { ok = false, message = ex.Message });
        }
        return SafeRedirect(returnUrl);
    }

    /// <summary>Частичное представление с эффективными правами папки (для модального окна)</summary>
    [HttpGet]
    public async Task<IActionResult> Permissions(Guid id, string? returnUrl)
    {
        var folder = await _mediator.Send(new GetFolderByIdQuery { Id = id });
        if (folder == null) return NotFound();

        var permissions = await _mediator.Send(new GetFolderPermissionsQuery { FolderId = id });
        ViewBag.FolderId = folder.Id;
        ViewBag.FolderName = folder.Name;
        ViewBag.ReturnUrl = returnUrl;
        ViewBag.Users = await _mediator.Send(new GetAllUsersQuery());
        ViewBag.CanManagePermissions = IsAdmin();
        return PartialView("_FolderPermissions", permissions);
    }

    /// <summary>Выдать/изменить права пользователя на папку</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPermission(Guid id, Guid userId, bool canRead, bool canEdit, bool canApprove, bool canDelete, string? returnUrl)
    {
        if (!IsAdmin()) return Forbid();

        try
        {
            await _mediator.Send(new SetFolderPermissionCommand
            {
                FolderId = id,
                UserId = userId,
                CanRead = canRead,
                CanEdit = canEdit,
                CanApprove = canApprove,
                CanDelete = canDelete
            });
            TempData["Success"] = "Права доступа к папке обновлены";
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or FluentValidation.ValidationException)
        {
            TempData["Error"] = ex.Message;
        }
        return SafeRedirect(returnUrl);
    }

    /// <summary>Отозвать права пользователя на папку</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePermission(Guid id, Guid userId, string? returnUrl)
    {
        if (!IsAdmin()) return Forbid();

        try
        {
            await _mediator.Send(new RemoveFolderPermissionCommand
            {
                FolderId = id,
                UserId = userId
            });
            TempData["Success"] = "Права доступа к папке отозваны";
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or FluentValidation.ValidationException)
        {
            TempData["Error"] = ex.Message;
        }
        return SafeRedirect(returnUrl);
    }

    private bool IsAdmin()
    {
        return User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
    }

    /// <summary>Возврат по returnUrl только для локальных адресов</summary>
    private IActionResult SafeRedirect(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction("Index", "Document");
    }
}
