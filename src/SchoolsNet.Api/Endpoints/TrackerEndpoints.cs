using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Tracker;

namespace SchoolsNet.Api.Endpoints;

public static class TrackerEndpoints
{
    public static RouteGroupBuilder MapTrackerEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/tracker");
        group.MapGet("/classes", ListClassesAsync);
        group.MapGet("/classes/{groupId:guid}", GetClassAsync);
        group.MapGet("/", GetAllAsync);
        group.MapGet("/gaps", GapsAsync);
        group.MapPost("/judgements", RecordAsync);
        group.MapPost("/ingest", IngestAsync);
        return api;
    }

    private static async Task<IResult> ListClassesAsync(
        ListTrackerClassesHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListTrackerClassesQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> GetClassAsync(
        Guid groupId,
        string? academicYear,
        string? term,
        GetTrackerClassHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetTrackerClassQuery(groupId, academicYear, term),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> GetAllAsync(
        string? academicYear,
        string? term,
        GetTrackerClassHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetTrackerClassQuery(null, academicYear, term),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> GapsAsync(
        Guid? groupId,
        string? academicYear,
        string? term,
        GetTrackerGapsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetTrackerGapsQuery(groupId, academicYear, term),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> RecordAsync(
        RecordFormativeJudgementCommand command,
        RecordFormativeJudgementHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> IngestAsync(
        string? academicYear,
        IngestMisAssessmentsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new IngestMisAssessmentsCommand(academicYear), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }
}
