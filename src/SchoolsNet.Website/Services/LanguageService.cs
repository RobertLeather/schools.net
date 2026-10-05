using System.Globalization;
using Microsoft.AspNetCore.Localization;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Website.Services;

public sealed class LanguageService
{
    private readonly SessionState _session;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public LanguageService(SessionState session, IHttpContextAccessor httpContextAccessor)
    {
        _session = session;
        _httpContextAccessor = httpContextAccessor;
    }

    public IReadOnlyCollection<string> Supported => SupportedLanguages.All;

    public string Current => _session.Language;

    public void SetLanguage(string culture)
    {
        var normalised = SupportedLanguages.Normalise(culture);
        _session.Language = normalised;
        ApplyCulture(normalised);
        TryPersistCookie(normalised);
        _session.NotifyChanged();
    }

    public void ApplyCurrentCulture() => ApplyCulture(_session.Language);

    public RequestCulture CreateRequestCulture() => new(_session.Language);

    private static void ApplyCulture(string culture)
    {
        var cultureInfo = CultureInfo.GetCultureInfo(culture);
        CultureInfo.CurrentCulture = cultureInfo;
        CultureInfo.CurrentUICulture = cultureInfo;
    }

    private void TryPersistCookie(string culture)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null || httpContext.Response.HasStarted)
        {
            return;
        }

        httpContext.Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = httpContext.Request.IsHttps,
                HttpOnly = false
            });
    }
}
