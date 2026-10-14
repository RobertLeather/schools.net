using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Tenancy;

namespace SchoolsNet.Api.Endpoints;

public static class YearEndpoints
{
    public static RouteGroupBuilder MapYearEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/years");

        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);

        return api;
    }

    private static async Task<IResult> ListAsync(
        Guid? countryId,
        ListYearsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListYearsQuery(countryId), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateAsync(
        CreateYearRequest body,
        CreateYearHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateYearCommand(body.CountryId, body.Name ?? string.Empty, body.Sequence),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        GetYearHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetYearQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateYearRequest body,
        UpdateYearHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new UpdateYearCommand(id, body.CountryId, body.Name ?? string.Empty, body.Sequence),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        DeleteYearHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteYearCommand(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private sealed record CreateYearRequest(Guid CountryId, string? Name, int Sequence);

    private sealed record UpdateYearRequest(Guid CountryId, string? Name, int Sequence);
}
