using CMDocumentRepository.Application.Queries;
using CMDocumentRepository.Presentation.Helpers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CMDocumentRepository.Presentation.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IMediator _mediator;

    public HomeController(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IActionResult> Index()
    {
        var userId = GetUserId();
        var currentOrgId = OrganizationContext.Get(HttpContext);

        if (userId.HasValue)
        {
            var documents = await _mediator.Send(new GetMyDocumentsQuery { UserId = userId.Value, OrganizationId = currentOrgId });
            var tasks = await _mediator.Send(new GetMyTasksQuery { UserId = userId.Value });
            var approvals = await _mediator.Send(new GetPendingApprovalsQuery { ApproverId = userId.Value });

            ViewBag.MyDocuments = documents.Count;
            ViewBag.MyTasks = tasks.Count;
            ViewBag.PendingApprovals = approvals.Count;
        }

        // Выбор организации (scope работы)
        ViewBag.Organizations = await _mediator.Send(new GetAllOrganizationsQuery());
        ViewBag.CurrentOrganizationId = currentOrgId;

        return View();
    }

    /// <summary>Выбор текущей организации (scope работы)</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SelectOrganization(Guid? organizationId)
    {
        if (organizationId.HasValue && organizationId.Value != Guid.Empty)
            OrganizationContext.Set(Response, organizationId.Value);
        else
            OrganizationContext.Clear(HttpContext.Response);

        return RedirectToAction(nameof(Index));
    }

    private Guid? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null ? Guid.Parse(claim.Value) : null;
    }
}
