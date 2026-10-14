using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Tenancy;

namespace SchoolsNet.Api.Endpoints;

public static class CountryEndpoints
{
    public static RouteGroupBuilder MapCountryEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/countries");

        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);

        return api;
    }

    private static async Task<IResult> ListAsync(
        ListCountriesHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListCountriesQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateAsync(
        CreateCountryRequest body,
        CreateCountryHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateCountryCommand(body.Name ?? string.Empty, body.CountryCode ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        GetCountryHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetCountryQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateCountryRequest body,
        UpdateCountryHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new UpdateCountryCommand(id, body.Name ?? string.Empty, body.CountryCode ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        DeleteCountryHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteCountryCommand(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private sealed record CreateCountryRequest(string? Name, string? CountryCode);

    private sealed record UpdateCountryRequest(string? Name, string? CountryCode);
}
