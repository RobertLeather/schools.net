using System.Globalization;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Localization;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Website.Components;
using SchoolsNet.Website.Services;

var builder = WebApplication.CreateBuilder(args);

// UiStrings.resx embeds as SchoolsNet.Website.UiStrings — do not set ResourcesPath
// or the localizer looks for SchoolsNet.Website.Resources.UiStrings and misses keys.
builder.Services.AddLocalization();

var supportedCultures = SupportedLanguages.Launch
    .Select(c => new CultureInfo(c))
    .ToList();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("en");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    options.RequestCultureProviders =
    [
        new QueryStringRequestCultureProvider(),
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    ];
});

builder.Services.AddHttpContextAccessor();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddHttpClient<ApiClient>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:8080";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
});
builder.Services.AddHttpClient("Api", client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:8080";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
});

builder.Services.AddScoped<SessionState>();
builder.Services.AddScoped<LanguageService>();
builder.Services.AddScoped<ThemeService>();
builder.Services.AddScoped<SessionRestoreService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseRequestLocalization();
app.UseAntiforgery();
app.UseStaticFiles();
app.MapStaticAssets();
app.MapGet("/culture", async (
    string culture,
    string? redirectUri,
    string? tenant,
    HttpContext http,
    IHttpClientFactory httpClientFactory,
    CancellationToken cancellationToken) =>
{
    var requestedCulture = SupportedLanguages.Normalise(culture);
    var targetCulture = requestedCulture;
    var rawTenant = tenant;
    if (string.IsNullOrWhiteSpace(rawTenant))
    {
        http.Request.Cookies.TryGetValue(WebsiteSessionCookies.TenantCookieName, out rawTenant);
    }

    if (WebsiteSessionCookies.TryNormaliseTenant(rawTenant, out var tenantSlug))
    {
        var client = httpClientFactory.CreateClient("Api");
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/v1/tenants/current/languages");
        request.Headers.TryAddWithoutValidation("X-Tenant-Slug", tenantSlug);
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var languages = await response.Content.ReadFromJsonAsync<List<CountryLanguageOption>>(
            cancellationToken: cancellationToken) ?? [];
        var allowedCultures = languages
            .Where(language => SupportedLanguages.IsSupported(language.CultureCode))
            .Select(language => SupportedLanguages.Normalise(language.CultureCode))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!allowedCultures.Contains(requestedCulture))
        {
            using var tenantRequest = new HttpRequestMessage(HttpMethod.Get, "api/v1/tenants/current");
            tenantRequest.Headers.TryAddWithoutValidation("X-Tenant-Slug", tenantSlug);
            using var tenantResponse = await client.SendAsync(tenantRequest, cancellationToken);
            if (!tenantResponse.IsSuccessStatusCode)
            {
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            var tenantSettings = await tenantResponse.Content.ReadFromJsonAsync<TenantCultureSettings>(
                cancellationToken: cancellationToken);
            targetCulture = languages
                .Where(language => SupportedLanguages.IsSupported(language.CultureCode))
                .Select(language => SupportedLanguages.Normalise(language.CultureCode))
                .FirstOrDefault(language => string.Equals(
                    language,
                    tenantSettings?.DefaultLanguage,
                    StringComparison.OrdinalIgnoreCase))
                ?? languages
                    .Where(language => SupportedLanguages.IsSupported(language.CultureCode))
                    .Select(language => SupportedLanguages.Normalise(language.CultureCode))
                    .FirstOrDefault()
                ?? "en";
        }
    }

    LanguageService.WriteCultureCookie(http.Response, targetCulture, http.Request.IsHttps);
    http.Response.Headers.CacheControl = "no-store";
    return Results.LocalRedirect(WebsiteSessionCookies.SafeLocalPath(redirectUri, "/"));
});
app.MapGet("/theme", (string theme, string? redirectUri, HttpContext http) =>
{
    ThemeService.WriteThemeCookie(http.Response, theme, http.Request.IsHttps);
    http.Response.Headers.CacheControl = "no-store";
    return Results.LocalRedirect(WebsiteSessionCookies.SafeLocalPath(redirectUri, "/mis"));
});
app.MapGet("/session", (
    string? sid,
    string? tenant,
    string? culture,
    string? theme,
    string? redirectUri,
    string? exp,
    HttpContext http) =>
{
    http.Response.Headers.CacheControl = "no-store";
    var target = WebsiteSessionCookies.SafeLocalPath(redirectUri, "/mis");
    if (!WebsiteSessionCookies.IsValidSessionId(sid)
        || !WebsiteSessionCookies.TryNormaliseTenant(tenant, out var slug))
    {
        return Results.LocalRedirect("/login");
    }

    WebsiteSessionCookies.Write(
        http.Response,
        sid!.Trim(),
        slug,
        WebsiteSessionCookies.ParseExpiry(exp),
        http.Request.IsHttps);

    if (!string.IsNullOrWhiteSpace(theme))
    {
        ThemeService.WriteThemeCookie(http.Response, theme, http.Request.IsHttps);
    }

    return string.IsNullOrWhiteSpace(culture)
        ? Results.LocalRedirect(target)
        : Results.LocalRedirect(
            $"/culture?culture={Uri.EscapeDataString(culture)}"
            + $"&tenant={Uri.EscapeDataString(slug)}"
            + $"&redirectUri={Uri.EscapeDataString(target)}");
});
app.MapGet("/session/clear", (string? redirectUri, HttpContext http) =>
{
    WebsiteSessionCookies.Clear(http.Response, http.Request.IsHttps);
    ThemeService.ClearThemeCookie(http.Response, http.Request.IsHttps);
    http.Response.Headers.CacheControl = "no-store";
    return Results.LocalRedirect(WebsiteSessionCookies.SafeLocalPath(redirectUri, "/"));
});
app.MapGet("/app", (HttpRequest request) => LocalMis(request, "/mis"));
app.MapGet("/app/{*rest}", (string rest, HttpRequest request) =>
    LocalMis(request, string.IsNullOrEmpty(rest) ? "/mis" : "/mis/" + rest));
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static IResult LocalMis(HttpRequest request, string path)
{
    var query = request.QueryString.HasValue ? request.QueryString.Value : string.Empty;
    return Results.LocalRedirect(path + query);
}

internal sealed record TenantCultureSettings(string? DefaultLanguage);
