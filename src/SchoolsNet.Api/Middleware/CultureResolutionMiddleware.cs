using System.Globalization;
using Microsoft.AspNetCore.Localization;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Infrastructure.Context;

namespace SchoolsNet.Api.Middleware;

/// <summary>
/// Culture order: user preferred language → Accept-Language → tenant default → first country language → en.
/// </summary>
public sealed class CultureResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public CultureResolutionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(
        HttpContext context,
        UserContext userContext,
        TenantContext tenantContext,
        ILanguageRepository languages)
    {
        var availableCultures = tenantContext.CountryId is Guid countryId
            ? (await languages.ListByCountryIdAsync(countryId, context.RequestAborted))
                .Where(language => !language.IsDeleted)
                .Select(language => language.CultureCode)
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var culture = ResolveCulture(context, userContext, tenantContext, availableCultures);
        var cultureInfo = CultureInfo.GetCultureInfo(culture);

        CultureInfo.CurrentCulture = cultureInfo;
        CultureInfo.CurrentUICulture = cultureInfo;

        context.Features.Set<IRequestCultureFeature>(
            new RequestCultureFeature(new RequestCulture(cultureInfo), provider: null));

        await _next(context);
    }

    private static string ResolveCulture(
        HttpContext context,
        UserContext userContext,
        TenantContext tenantContext,
        IReadOnlySet<string> availableCultures)
    {
        if (userContext.IsAuthenticated
            && !string.IsNullOrWhiteSpace(userContext.PreferredLanguage)
            && IsAvailable(userContext.PreferredLanguage, availableCultures))
        {
            return SupportedLanguages.Normalise(userContext.PreferredLanguage);
        }

        var acceptLanguage = context.Request.Headers.AcceptLanguage.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(acceptLanguage))
        {
            foreach (var segment in acceptLanguage.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                var tag = segment.Split(';', 2)[0].Trim();
                if (tag.Length >= 2 && IsAvailable(tag[..2], availableCultures))
                {
                    return SupportedLanguages.Normalise(tag);
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(tenantContext.DefaultLanguage)
            && IsAvailable(tenantContext.DefaultLanguage, availableCultures))
        {
            return SupportedLanguages.Normalise(tenantContext.DefaultLanguage);
        }

        var firstAvailable = availableCultures
            .Where(SupportedLanguages.IsSupported)
            .OrderBy(culture => culture, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
        if (firstAvailable is not null)
        {
            return SupportedLanguages.Normalise(firstAvailable);
        }

        return "en";
    }

    private static bool IsAvailable(string culture, IReadOnlySet<string> availableCultures) =>
        SupportedLanguages.IsSupported(culture)
        && availableCultures.Contains(SupportedLanguages.Normalise(culture));
}
