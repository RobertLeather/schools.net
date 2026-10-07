using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Api.Endpoints;

public static class IdpEndpoints
{
    public static RouteGroupBuilder MapIdpEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/settings/idp");
        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        return api;
    }

    private static async Task<IResult> ListAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        ISchoolUserRepository users,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        if (!tenant.IsResolved)
        {
            return ApiResults.FromFailure(localizer, AppErrorCodes.TenantNotResolved, StatusCodes.Status400BadRequest);
        }

        if (!user.IsAuthenticated)
        {
            return ApiResults.FromFailure(localizer, AppErrorCodes.Unauthorized, StatusCodes.Status401Unauthorized);
        }

        if (!RoleFieldFilter.IsSchoolAdmin(user.Roles))
        {
            return ApiResults.FromFailure(localizer, AppErrorCodes.Forbidden, StatusCodes.Status403Forbidden);
        }

        var configs = await users.ListIdpConfigsAsync(cancellationToken);
        var dtos = configs.Select(ToDto).ToList();
        return Results.Json(dtos);
    }

    private static async Task<IResult> CreateAsync(
        CreateIdpRequest body,
        ICurrentTenant tenant,
        ICurrentUser user,
        ISchoolUserRepository users,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        if (!tenant.IsResolved)
        {
            return ApiResults.FromFailure(localizer, AppErrorCodes.TenantNotResolved, StatusCodes.Status400BadRequest);
        }

        if (!user.IsAuthenticated)
        {
            return ApiResults.FromFailure(localizer, AppErrorCodes.Unauthorized, StatusCodes.Status401Unauthorized);
        }

        if (!RoleFieldFilter.IsSchoolAdmin(user.Roles))
        {
            return ApiResults.FromFailure(localizer, AppErrorCodes.Forbidden, StatusCodes.Status403Forbidden);
        }

        if (!Enum.TryParse<IdpProviderType>(body.ProviderType, ignoreCase: true, out var providerType))
        {
            return ApiResults.FromFailure(localizer, AppErrorCodes.ValidationFailed, StatusCodes.Status400BadRequest);
        }

        IdpConfig config;
        try
        {
            config = IdpConfig.Create(
                providerType,
                body.Name ?? string.Empty,
                body.Authority,
                body.ClientId,
                body.MetadataXml,
                body.MetadataUrl,
                body.IsEnabled ?? true,
                body.ClientSecret,
                body.BackchannelAuthority);
        }
        catch (ArgumentException)
        {
            return ApiResults.FromFailure(localizer, AppErrorCodes.ValidationFailed, StatusCodes.Status400BadRequest);
        }

        await users.AddIdpConfigAsync(config, cancellationToken);
        return Results.Json(ToDto(config), statusCode: StatusCodes.Status201Created);
    }

    private static IdpConfigDto ToDto(IdpConfig config) =>
        new(
            config.Id,
            config.ProviderType.ToString(),
            config.Name,
            config.Authority,
            config.ClientId,
            config.MetadataUrl,
            config.IsEnabled,
            config.CreatedAt);

    private sealed record CreateIdpRequest(
        string? ProviderType,
        string? Name,
        string? Authority,
        string? ClientId,
        string? ClientSecret,
        string? BackchannelAuthority,
        string? MetadataXml,
        string? MetadataUrl,
        bool? IsEnabled);

    private sealed record IdpConfigDto(
        Guid Id,
        string ProviderType,
        string Name,
        string? Authority,
        string? ClientId,
        string? MetadataUrl,
        bool IsEnabled,
        DateTimeOffset CreatedAt);
}
