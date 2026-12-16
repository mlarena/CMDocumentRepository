using CMDocumentRepository.Application.Queries;
using CMDocumentRepository.Presentation.Helpers;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CMDocumentRepository.Presentation.ViewComponents;

/// <summary>
/// Переключатель текущей организации в navbar
/// </summary>
public class OrganizationSwitcherViewComponent : ViewComponent
{
    private readonly IMediator _mediator;

    public OrganizationSwitcherViewComponent(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var organizations = await _mediator.Send(new GetAllOrganizationsQuery());
        ViewBag.CurrentOrganizationId = Helpers.OrganizationContext.Get(HttpContext);
        return View(organizations);
    }
}
