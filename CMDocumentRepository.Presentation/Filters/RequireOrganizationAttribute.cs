using CMDocumentRepository.Presentation.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CMDocumentRepository.Presentation.Filters;

/// <summary>
/// Блокирует работу с документами/задачами/изделиями без выбранной организации:
/// при отсутствии cookie CurrentOrganizationId перенаправляет на главную страницу
/// с сообщением о необходимости выбора организации.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequireOrganizationAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (OrganizationContext.Get(context.HttpContext) == null)
        {
            if (context.Controller is Controller controller)
            {
                controller.TempData["Error"] = "Сначала выберите организацию в переключателе в верхней панели";
            }
            context.Result = new RedirectToActionResult("Index", "Home", null);
            return;
        }
        base.OnActionExecuting(context);
    }
}
