using System.Globalization;
using Microsoft.AspNetCore.Localization;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Website.Services;

public sealed record CountryLanguageOption(string Name, string CultureCode);

public sealed class LanguageService
{
    private static readonly IReadOnlyList<CountryLanguageOption> GlobalOptions =
        SupportedLanguages.All.Select(culture => new CountryLanguageOption(culture, culture)).ToArray();

    private readonly SessionState _session;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private IReadOnlyList<CountryLanguageOption>? _countryLanguages;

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

    public IReadOnlyCollection<string> Supported => _countryLanguages is null
        ? SupportedLanguages.All
        : _countryLanguages.Select(language => language.CultureCode)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public IReadOnlyList<CountryLanguageOption> Options => _countryLanguages ?? GlobalOptions;

    public bool HasOptions => _countryLanguages is null || _countryLanguages.Count > 0;

    public string Current => _session.Language;

    public event Action? CountryLanguagesChanged;

    public bool HasPersistedCookie =>
        _httpContextAccessor.HttpContext?.Request.Cookies.ContainsKey(
            CookieRequestCultureProvider.DefaultCookieName) == true;

    public void SetLanguage(string culture)
    {
        var normalised = SupportedLanguages.Normalise(culture);
        if (_countryLanguages is not null
            && !_countryLanguages.Any(language => string.Equals(
                language.CultureCode,
                normalised,
                StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        _session.Language = normalised;
        ApplyCulture(normalised);
        TryPersistCookie(normalised);
        _session.NotifyChanged();
    }

    public bool SetCountryLanguages(
        IEnumerable<CountryLanguageOption> languages,
        string? defaultCulture)
    {
        _countryLanguages = languages
            .Where(language => SupportedLanguages.IsSupported(language.CultureCode))
            .GroupBy(language => language.CultureCode, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(language => language.Name, StringComparer.CurrentCulture)
            .ToList();
        CountryLanguagesChanged?.Invoke();

        var selected = _countryLanguages.FirstOrDefault(language =>
            string.Equals(language.CultureCode, Current, StringComparison.OrdinalIgnoreCase))
            ?? _countryLanguages.FirstOrDefault(language =>
                string.Equals(language.CultureCode, defaultCulture, StringComparison.OrdinalIgnoreCase))
            ?? _countryLanguages.FirstOrDefault();

        if (selected is null)
        {
            var reset = !string.Equals(Current, "en", StringComparison.OrdinalIgnoreCase);
            _session.Language = "en";
            ApplyCulture("en");
            return reset;
        }

        var changed = !string.Equals(Current, selected.CultureCode, StringComparison.OrdinalIgnoreCase);
        _session.Language = selected.CultureCode;
        ApplyCulture(selected.CultureCode);
        return changed;
    }

    public void ClearCountryLanguages()
    {
        _countryLanguages = null;
        CountryLanguagesChanged?.Invoke();
    }

    public void ApplyCurrentCulture() => ApplyCulture(_session.Language);

    public RequestCulture CreateRequestCulture() => new(_session.Language);

    /// <summary>
    /// Interactive Server captures culture when the circuit starts. Persist the cookie
    /// on a real HTTP response, then force-load so the next circuit uses the new culture.
    /// </summary>
    public static string SwitchPath(string culture, string redirectUri, string? tenantSlug = null)
    {
        var normalised = SupportedLanguages.Normalise(culture);
        var target = string.IsNullOrWhiteSpace(redirectUri) ? "/" : redirectUri;
        var path = $"/culture?culture={Uri.EscapeDataString(normalised)}"
            + $"&redirectUri={Uri.EscapeDataString(target)}";
        if (WebsiteSessionCookies.TryNormaliseTenant(tenantSlug, out var slug))
        {
            path += $"&tenant={Uri.EscapeDataString(slug)}";
        }

        return path;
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
