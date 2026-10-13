using System.Globalization;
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
app.MapGet("/culture", (string culture, string? redirectUri, HttpContext http) =>
{
    LanguageService.WriteCultureCookie(http.Response, culture, http.Request.IsHttps);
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

    if (!string.IsNullOrWhiteSpace(culture))
    {
        LanguageService.WriteCultureCookie(http.Response, culture, http.Request.IsHttps);
    }

    if (!string.IsNullOrWhiteSpace(theme))
    {
        ThemeService.WriteThemeCookie(http.Response, theme, http.Request.IsHttps);
    }

    return Results.LocalRedirect(target);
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
