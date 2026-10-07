using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Attendance;
using SchoolsNet.Application.Behaviour;
using SchoolsNet.Application.Safeguarding;

namespace SchoolsNet.Api.Endpoints;

public static class SafeguardingEndpoints
{
    public static RouteGroupBuilder MapSafeguardingEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/pupils/{id:guid}/attendance", GetPupilAttendanceAsync);
        api.MapGet("/pupils/{id:guid}/behaviour", GetPupilBehaviourAsync);
        api.MapGet("/pupils/{id:guid}/send-plans", ListSendPlansAsync);
        api.MapPost("/pupils/{id:guid}/send-plans", CreateSendPlanAsync);
        api.MapGet("/pupils/{id:guid}/safeguarding", ListConcernsAsync);
        api.MapPost("/pupils/{id:guid}/safeguarding", RecordConcernAsync);
        api.MapGet("/pupils/{id:guid}/safeguarding-context", GetContextAsync);
        return api;
    }

    private static async Task<IResult> GetPupilAttendanceAsync(
        Guid id,
        DateOnly? from,
        DateOnly? to,
        GetPupilAttendanceHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetPupilAttendanceQuery(id, from, to), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> GetPupilBehaviourAsync(
        Guid id,
        DateOnly? from,
        DateOnly? to,
        string? category,
        string? status,
        GetPupilBehaviourTimelineHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetPupilBehaviourTimelineQuery(id, from, to, category, status),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListSendPlansAsync(
        Guid id,
        ListSendPlansHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListSendPlansQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateSendPlanAsync(
        Guid id,
        CreateSendPlanRequest body,
        CreateSendPlanHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateSendPlanCommand(
                id,
                body.PlanType ?? string.Empty,
                body.Summary ?? string.Empty,
                body.ReviewDate,
                body.Status),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> ListConcernsAsync(
        Guid id,
        ListSafeguardingConcernsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListSafeguardingConcernsQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> RecordConcernAsync(
        Guid id,
        RecordConcernRequest body,
        RecordSafeguardingConcernHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new RecordSafeguardingConcernCommand(
                id,
                body.OccurredAt ?? DateTimeOffset.UtcNow,
                body.Category ?? string.Empty,
                body.Notes ?? string.Empty,
                body.LinkedIncidentId),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> GetContextAsync(
        Guid id,
        GetSafeguardingContextHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetSafeguardingContextQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private sealed record CreateSendPlanRequest(string? PlanType, string? Summary, DateOnly? ReviewDate, string? Status);

    private sealed record RecordConcernRequest(
        DateTimeOffset? OccurredAt,
        string? Category,
        string? Notes,
        Guid? LinkedIncidentId);
}
