using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Tenancy;

namespace SchoolsNet.Api.Endpoints;

public static class LanguageEndpoints
{
    public static RouteGroupBuilder MapLanguageEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/languages");

        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);

        return api;
    }

    private static async Task<IResult> ListAsync(
        ListLanguagesHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListLanguagesQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateAsync(
        CreateLanguageRequest body,
        CreateLanguageHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateLanguageCommand(body.CountryId, body.Name ?? string.Empty, body.CultureCode ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        GetLanguageHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetLanguageQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateLanguageRequest body,
        UpdateLanguageHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new UpdateLanguageCommand(id, body.Name ?? string.Empty, body.CultureCode ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        DeleteLanguageHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteLanguageCommand(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private sealed record CreateLanguageRequest(Guid CountryId, string? Name, string? CultureCode);

    private sealed record UpdateLanguageRequest(string? Name, string? CultureCode);
}
