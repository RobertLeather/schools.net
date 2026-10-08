using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Statutory;

namespace SchoolsNet.Api.Endpoints;

public static class CensusEndpoints
{
    public static RouteGroupBuilder MapCensusEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/returns/census");
        group.MapGet("", ListAsync);
        group.MapPost("", CreateAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/{id:guid}/collect", CollectAsync);
        group.MapPost("/{id:guid}/validate", ValidateAsync);
        group.MapPut("/{id:guid}/members/{memberId:guid}/override", OverrideAsync);
        group.MapPost("/{id:guid}/submit", SubmitAsync);
        return api;
    }

    private static async Task<IResult> ListAsync(
        string? returnType,
        ListCensusReturnsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListCensusReturnsQuery(returnType), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateAsync(
        CreateCensusRequest body,
        CreateCensusReturnHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateCensusReturnCommand(body.ReturnType ?? string.Empty, body.AcademicYear ?? string.Empty, body.CensusDate),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        GetCensusReturnHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetCensusReturnQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CollectAsync(
        Guid id,
        CollectCensusHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CollectCensusCommand(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ValidateAsync(
        Guid id,
        ValidateCensusHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ValidateCensusCommand(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> OverrideAsync(
        Guid id,
        Guid memberId,
        OverrideCensusRequest body,
        OverrideCensusFieldHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new OverrideCensusFieldCommand(id, memberId, body.FieldName ?? string.Empty, body.Value, body.Reason ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> SubmitAsync(
        Guid id,
        SubmitCensusHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new SubmitCensusCommand(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private sealed record CreateCensusRequest(string? ReturnType, string? AcademicYear, DateOnly CensusDate);

    private sealed record OverrideCensusRequest(string? FieldName, string? Value, string? Reason);
}
