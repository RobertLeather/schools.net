using System.Globalization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Localization;
using SchoolsNet.Api.Endpoints;
using SchoolsNet.Api.Middleware;
using SchoolsNet.Api.Security;
using SchoolsNet.Application.DependencyInjection;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddLocalization();
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var cultures = SupportedLanguages.Launch
        .Select(c => new CultureInfo(c))
        .ToList();

    options.DefaultRequestCulture = new RequestCulture("en");
    options.SupportedCultures = cultures;
    options.SupportedUICultures = cultures;
    options.RequestCultureProviders.Clear();
});

builder.Services.AddAuthRateLimiting();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Website", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5247",
                "https://localhost:7295",
                "http://localhost:8081",
                "http://website:8081")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseCors("Website");
app.UseRequestLocalization();
app.UseMiddleware<AccessLoggingMiddleware>();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseMiddleware<SessionAuthMiddleware>();
app.UseMiddleware<CultureResolutionMiddleware>();
app.UseRateLimiter();

app.MapOpenApi();

app.MapHealthChecks("/healthz", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live")
});

app.MapHealthChecks("/readyz", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

var api = app.MapGroup("/api/v1");
api.MapAuthEndpoints();
api.MapTenantEndpoints();
api.MapCountryEndpoints();
api.MapLanguageEndpoints();
api.MapYearEndpoints();
api.MapPupilEndpoints();
api.MapStaffEndpoints();
api.MapContactEndpoints();
api.MapIdpEndpoints();
api.MapGroupEndpoints();
api.MapAttendanceEndpoints();
api.MapBehaviourEndpoints();
api.MapSafeguardingEndpoints();
api.MapMealEndpoints();
api.MapCensusEndpoints();
api.MapAssessmentEndpoints();
api.MapTransferEndpoints();
api.MapReportEndpoints();
api.MapTrackerEndpoints();
api.MapRoleHomeEndpoints();
api.MapModuleEndpoints();
api.MapProgressEndpoints();
api.MapAnalyticsEndpoints();
api.MapExamEndpoints();
api.MapCommunicateEndpoints();
api.MapEventEndpoints();
api.MapObserveEndpoints();
api.MapMatDashboardEndpoints();

app.Run();

public partial class Program;
