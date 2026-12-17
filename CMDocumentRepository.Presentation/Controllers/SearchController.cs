using CMDocumentRepository.Application.Queries;
using CMDocumentRepository.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using CMDocumentRepository.Presentation.Filters;

namespace CMDocumentRepository.Presentation.Controllers;

[Authorize]
[RequireOrganization]
public class SearchController : Controller
{
    private readonly IMediator _mediator;

    public SearchController(IMediator mediator)
    {
        _mediator = mediator;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Results(string? keyword, DocumentStatus? status, Guid? categoryId, Guid? documentTypeId, DateTime? dateFrom, DateTime? dateTo)
    {
        var documents = await _mediator.Send(new SearchDocumentsQuery
        {
            Keyword = keyword,
            Status = status,
            CategoryId = categoryId,
            DocumentTypeId = documentTypeId,
            DateFrom = dateFrom,
            DateTo = dateTo
        });

        ViewBag.Keyword = keyword;
        ViewBag.Status = status;
        ViewBag.CategoryId = categoryId;
        ViewBag.DocumentTypeId = documentTypeId;
        ViewBag.DateFrom = dateFrom;
        ViewBag.DateTo = dateTo;

        return View(documents);
    }

    /// <summary>Автокомплит по названию документа: последние 10 совпадений</summary>
    [HttpGet]
    public async Task<IActionResult> Suggest(string term)
    {
        if (string.IsNullOrWhiteSpace(term) || term.Trim().Length < 3)
            return Json(Array.Empty<object>());

        var docs = await _mediator.Send(new GetDocumentSuggestionsQuery { Term = term.Trim() });

        return Json(docs.Select(d => new
        {
            id = d.Id,
            title = d.Title,
            number = d.DocumentNumber
        }));
    }
}
