using CMDocumentRepository.Application.Commands;
using CMDocumentRepository.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMDocumentRepository.Presentation.Controllers;

/// <summary>
/// Справочник организаций
/// </summary>
[Authorize(Roles = "SuperAdmin,Admin")]
public class OrganizationController : Controller
{
    private readonly IMediator _mediator;

    public OrganizationController(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IActionResult> Index()
    {
        var organizations = await _mediator.Send(new GetAllOrganizationsQuery());
        return View(organizations);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateOrganizationCommand model)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            await _mediator.Send(model);
            TempData["Success"] = "Организация создана";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var organization = await _mediator.Send(new GetOrganizationByIdQuery { Id = id });
        if (organization == null) return NotFound();

        return View(new UpdateOrganizationCommand
        {
            Id = organization.Id,
            Name = organization.Name,
            ShortName = organization.ShortName,
            Description = organization.Description,
            IsActive = organization.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UpdateOrganizationCommand model)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            await _mediator.Send(model);
            TempData["Success"] = "Организация обновлена";
            return RedirectToAction(nameof(Index));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _mediator.Send(new DeleteOrganizationCommand { Id = id });
        TempData["Success"] = "Организация удалена";
        return RedirectToAction(nameof(Index));
    }
}
