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
        var requestCulture = ReadRequestCulture();
        if (!string.IsNullOrEmpty(requestCulture))
        {
            _session.Language = requestCulture;
        }

        ApplyCurrentCulture();
    }

    public IReadOnlyCollection<string> Supported => SupportedLanguages.All;

    public string Current => _session.Language;

    public bool HasPersistedCookie =>
        _httpContextAccessor.HttpContext?.Request.Cookies.ContainsKey(
            CookieRequestCultureProvider.DefaultCookieName) == true;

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

    /// <summary>
    /// Interactive Server captures culture when the circuit starts. Persist the cookie
    /// on a real HTTP response, then force-load so the next circuit uses the new culture.
    /// </summary>
    public static string SwitchPath(string culture, string redirectUri)
    {
        var normalised = SupportedLanguages.Normalise(culture);
        var target = string.IsNullOrWhiteSpace(redirectUri) ? "/" : redirectUri;
        return $"/culture?culture={Uri.EscapeDataString(normalised)}&redirectUri={Uri.EscapeDataString(target)}";
    }

    public static void WriteCultureCookie(HttpResponse response, string culture, bool secure)
    {
        var normalised = SupportedLanguages.Normalise(culture);
        response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(normalised)),
            CreateCookieOptions(secure));
    }

    private string? ReadRequestCulture()
    {
        var feature = _httpContextAccessor.HttpContext?.Features.Get<IRequestCultureFeature>();
        var ui = feature?.RequestCulture.UICulture.TwoLetterISOLanguageName;
        return string.IsNullOrWhiteSpace(ui) ? null : SupportedLanguages.Normalise(ui);
    }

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

        WriteCultureCookie(httpContext.Response, culture, httpContext.Request.IsHttps);
    }

    private static CookieOptions CreateCookieOptions(bool secure) => new()
    {
        Expires = DateTimeOffset.UtcNow.AddYears(1),
        IsEssential = true,
        SameSite = SameSiteMode.Lax,
        Secure = secure,
        HttpOnly = false,
        Path = "/"
    };
}
