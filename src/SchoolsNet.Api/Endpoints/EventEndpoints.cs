using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Events;

namespace SchoolsNet.Api.Endpoints;

public static class EventEndpoints
{
    public static RouteGroupBuilder MapEventEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/events");
        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapPost("/assign", AssignAsync);
        group.MapPost("/consent", ConsentAsync);
        group.MapPost("/attendance", AttendanceAsync);
        group.MapPost("/cancel", CancelAsync);
        return api;
    }

    private static async Task<IResult> ListAsync(
        ListSchoolEventsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListSchoolEventsQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateAsync(
        CreateSchoolEventCommand command,
        CreateSchoolEventHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> AssignAsync(
        AssignEventPupilsCommand command,
        AssignEventPupilsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ConsentAsync(
        RecordEventConsentCommand command,
        RecordEventConsentHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> AttendanceAsync(
        RecordEventAttendanceCommand command,
        RecordEventAttendanceHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CancelAsync(
        CancelSchoolEventCommand command,
        CancelSchoolEventHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }
}
