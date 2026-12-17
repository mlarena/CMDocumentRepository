using CMDocumentRepository.Application.Commands;
using CMDocumentRepository.Application.Queries;
using CMDocumentRepository.Presentation.Helpers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using CMDocumentRepository.Presentation.Filters;

namespace CMDocumentRepository.Presentation.Controllers;

/// <summary>
/// Справочник изготавливаемых изделий
/// </summary>
[Authorize]
[RequireOrganization]
public class ProductController : Controller
{
    private readonly IMediator _mediator;

    public ProductController(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IActionResult> Index(Guid? organizationId = null)
    {
        // Scope: если организация не указана явно — берём текущую из cookie
        var currentOrgId = organizationId ?? OrganizationContext.Get(HttpContext);

        var products = await _mediator.Send(new GetAllProductsQuery { OrganizationId = currentOrgId });
        ViewBag.CurrentOrganizationId = currentOrgId;
        ViewBag.Organizations = await _mediator.Send(new GetAllOrganizationsQuery());
        return View(products);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PrepareViewBag();
        return View(new CreateProductCommand { OrganizationId = OrganizationContext.Get(HttpContext) ?? Guid.Empty });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateProductCommand model)
    {
        if (!ModelState.IsValid)
        {
            await PrepareViewBag();
            return View(model);
        }

        try
        {
            var created = await _mediator.Send(model);
            TempData["Success"] = "Изделие создано";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (KeyNotFoundException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PrepareViewBag();
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var product = await _mediator.Send(new GetProductByIdQuery { Id = id });
        if (product == null) return NotFound();

        await PrepareViewBag();
        return View(new UpdateProductCommand
        {
            Id = product.Id,
            Name = product.Name,
            Designation = product.Designation,
            EquipmentType = product.EquipmentType,
            VersionNumberType = product.VersionNumberType,
            Appearance = product.Appearance,
            ImagePath = product.ImagePath,
            Description = product.Description,
            IsActive = product.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UpdateProductCommand model)
    {
        if (!ModelState.IsValid)
        {
            await PrepareViewBag();
            return View(model);
        }

        try
        {
            await _mediator.Send(model);
            TempData["Success"] = "Изделие обновлено";
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var product = await _mediator.Send(new GetProductByIdQuery { Id = id });
        if (product == null) return NotFound();

        // Документы для выбора в качестве разрешительных (в scope организации)
        ViewBag.Documents = await _mediator.Send(new GetPagedDocumentsQuery
        {
            PageNumber = 1,
            PageSize = 500,
            OrganizationId = product.OrganizationId
        });

        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _mediator.Send(new DeleteProductCommand { Id = id });
        TempData["Success"] = "Изделие удалено";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Добавить разрешительный документ к изделию (выбор из уже загруженных)</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDocument(AddProductDocumentCommand model)
    {
        var ok = await _mediator.Send(model);
        TempData[ok ? "Success" : "Error"] = ok
            ? "Разрешительный документ добавлен"
            : "Такой документ уже привязан к изделию";
        return RedirectToAction(nameof(Details), new { id = model.ProductId });
    }

    /// <summary>Удалить разрешительный документ</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveDocument(Guid id, Guid productId)
    {
        await _mediator.Send(new RemoveProductDocumentCommand { Id = id });
        TempData["Success"] = "Разрешительный документ удалён";
        return RedirectToAction(nameof(Details), new { id = productId });
    }

    /// <summary>Добавить характеристику изделия</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCharacteristic(AddProductCharacteristicCommand model)
    {
        await _mediator.Send(model);
        TempData["Success"] = "Характеристика добавлена";
        return RedirectToAction(nameof(Details), new { id = model.ProductId });
    }

    /// <summary>Удалить характеристику</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveCharacteristic(Guid id, Guid productId)
    {
        await _mediator.Send(new RemoveProductCharacteristicCommand { Id = id });
        TempData["Success"] = "Характеристика удалена";
        return RedirectToAction(nameof(Details), new { id = productId });
    }

    private async Task PrepareViewBag()
    {
        ViewBag.Organizations = await _mediator.Send(new GetAllOrganizationsQuery());
    }
}
