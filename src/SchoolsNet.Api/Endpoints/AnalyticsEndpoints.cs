using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Analytics;

namespace SchoolsNet.Api.Endpoints;

public static class AnalyticsEndpoints
{
    public static RouteGroupBuilder MapAnalyticsEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/analytics");
        group.MapGet("/", GetAsync);
        group.MapGet("/interventions", ListInterventionsAsync);
        group.MapPost("/interventions", OpenInterventionAsync);
        group.MapPost("/interventions/close", CloseInterventionAsync);
        group.MapGet("/sef", ListSefAsync);
        group.MapPost("/sef", RecordSefAsync);
        return api;
    }

    private static async Task<IResult> GetAsync(
        string? academicYear,
        string? checkpoint,
        GetAnalyticsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetAnalyticsQuery(academicYear, checkpoint), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListInterventionsAsync(
        string? academicYear,
        string? status,
        ListInterventionsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListInterventionsQuery(academicYear, status), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> OpenInterventionAsync(
        OpenInterventionCommand command,
        OpenInterventionHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CloseInterventionAsync(
        CloseInterventionCommand command,
        CloseInterventionHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListSefAsync(
        string? academicYear,
        ListSefEvidenceHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListSefEvidenceQuery(academicYear), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> RecordSefAsync(
        RecordSefEvidenceCommand command,
        RecordSefEvidenceHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }
}
