using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Tenancy;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Infrastructure.Context;

namespace SchoolsNet.Api.Endpoints;

public static class TenantEndpoints
{
    public static RouteGroupBuilder MapTenantEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/tenants/current", GetCurrentAsync);
        api.MapGet("/tenants/current/languages", GetCurrentLanguagesAsync);
        api.MapPut("/tenants/current/country", UpdateCountryAsync);
        api.MapPut("/tenants/current/language", UpdateDefaultLanguageAsync);

        var platform = api.MapGroup("/platform/tenants");
        platform.MapPost("/", ProvisionAsync);
        platform.MapGet("/", ListAsync);

        return api;
    }

    private static async Task<IResult> GetCurrentLanguagesAsync(
        TenantContext tenantContext,
        ILanguageRepository languages,
        CancellationToken cancellationToken)
    {
        if (!tenantContext.IsResolved || tenantContext.CountryId is not Guid countryId)
        {
            return Results.Json(Array.Empty<LanguageDto>());
        }

        var records = await languages.ListByCountryIdAsync(countryId, cancellationToken);
        var result = records
            .Where(language => !language.IsDeleted)
            .Select(LanguageMapper.ToDto)
            .ToList();
        return Results.Json(result);
    }

    private static async Task<IResult> UpdateCountryAsync(
        UpdateTenantCountryRequest body,
        UpdateTenantCountryHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new UpdateTenantCountryCommand(body.CountryId),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> GetCurrentAsync(
        TenantContext tenantContext,
        ITenantRepository tenants,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        if (!tenantContext.IsResolved || tenantContext.TenantId is null)
        {
            return ApiResults.FromFailure(localizer, AppErrorCodes.TenantNotResolved, StatusCodes.Status400BadRequest);
        }

        var tenant = await tenants.GetByIdAsync(tenantContext.TenantId.Value, cancellationToken);
        if (tenant is null || tenant.IsDeleted)
        {
            return ApiResults.FromFailure(localizer, AppErrorCodes.TenantNotFound, StatusCodes.Status404NotFound);
        }

        return Results.Json(TenantMapper.ToDto(tenant));
    }

    private static async Task<IResult> UpdateDefaultLanguageAsync(
        UpdateTenantLanguageRequest body,
        UpdateTenantDefaultLanguageHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new UpdateTenantDefaultLanguageCommand(body.Language ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ProvisionAsync(
        ProvisionTenantRequest body,
        ProvisionTenantHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<SchoolPhase>(body.Phase, ignoreCase: true, out var phase))
        {
            return ApiResults.FromFailure(localizer, AppErrorCodes.ValidationFailed, StatusCodes.Status400BadRequest);
        }

        var result = await handler.HandleAsync(
            new ProvisionTenantCommand(
                body.Slug ?? string.Empty,
                body.Name ?? string.Empty,
                phase,
                body.Urn,
                body.LaEstab,
                body.DefaultLanguage ?? "en",
                body.MatId,
                body.CountryId),
            cancellationToken);

        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> ListAsync(
        ITenantRepository tenants,
        CancellationToken cancellationToken)
    {
        var list = await tenants.ListAsync(cancellationToken);
        var dtos = list.Select(TenantMapper.ToDto).ToList();
        return Results.Json(dtos);
    }

    private sealed record ProvisionTenantRequest(
        string? Slug,
        string? Name,
        string? Phase,
        string? Urn,
        string? LaEstab,
        string? DefaultLanguage,
        Guid? MatId,
        Guid? CountryId);

    private sealed record UpdateTenantCountryRequest(Guid CountryId);
    private sealed record UpdateTenantLanguageRequest(string? Language);
}
