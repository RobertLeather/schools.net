using System.Globalization;
using Microsoft.AspNetCore.Localization;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Infrastructure.Context;

namespace SchoolsNet.Api.Middleware;

/// <summary>
/// Culture order: user preferred language → Accept-Language → tenant default → en.
/// </summary>
public sealed class CultureResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public CultureResolutionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(
        HttpContext context,
        UserContext userContext,
        TenantContext tenantContext)
    {
        var culture = ResolveCulture(context, userContext, tenantContext);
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
        TenantContext tenantContext)
    {
        if (userContext.IsAuthenticated
            && !string.IsNullOrWhiteSpace(userContext.PreferredLanguage)
            && SupportedLanguages.IsSupported(userContext.PreferredLanguage))
        {
            return SupportedLanguages.Normalise(userContext.PreferredLanguage);
        }

        var acceptLanguage = context.Request.Headers.AcceptLanguage.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(acceptLanguage))
        {
            foreach (var segment in acceptLanguage.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                var tag = segment.Split(';', 2)[0].Trim();
                if (tag.Length >= 2 && SupportedLanguages.IsSupported(tag[..2]))
                {
                    return SupportedLanguages.Normalise(tag);
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(tenantContext.DefaultLanguage)
            && SupportedLanguages.IsSupported(tenantContext.DefaultLanguage))
        {
            return SupportedLanguages.Normalise(tenantContext.DefaultLanguage);
        }

        return "en";
    }
}
