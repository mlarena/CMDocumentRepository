using CMDocumentRepository.Application.Commands;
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

    /// <summary>Возврат по returnUrl только для локальных адресов</summary>
    private IActionResult SafeRedirect(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction("Index", "Document");
    }
}
