namespace CMDocumentRepository.Presentation.Helpers;

/// <summary>
/// Текущая организация (scope работы). Хранится в cookie.
/// </summary>
public static class OrganizationContext
{
    public const string CookieName = "CurrentOrganizationId";

    /// <summary>Получить текущую организацию из cookie</summary>
    public static Guid? Get(HttpContext httpContext)
    {
        var value = httpContext.Request.Cookies[CookieName];
        return Guid.TryParse(value, out var id) ? id : null;
    }

    /// <summary>Установить текущую организацию в cookie (30 дней)</summary>
    public static void Set(HttpResponse response, Guid organizationId)
    {
        response.Cookies.Append(CookieName, organizationId.ToString(), new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(30)
        });
    }

    /// <summary>Сбросить выбранную организацию</summary>
    public static void Clear(HttpResponse response)
    {
        response.Cookies.Delete(CookieName);
    }
}
