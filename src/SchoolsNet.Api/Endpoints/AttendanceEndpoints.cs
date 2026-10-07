using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Attendance;

namespace SchoolsNet.Api.Endpoints;

public static class AttendanceEndpoints
{
    public static RouteGroupBuilder MapAttendanceEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/attendance");
        group.MapGet("/codes", ListCodesAsync);
        group.MapGet("/registers", ListRegistersAsync);
        group.MapPost("/registers", OpenRegisterAsync);
        group.MapGet("/registers/{id:guid}", GetRegisterAsync);
        group.MapPut("/registers/{id:guid}", SaveRegisterAsync);
        group.MapPost("/registers/{id:guid}/reopen", ReopenRegisterAsync);
        group.MapPut("/registers/{id:guid}/marks/{pupilId:guid}", AmendMarkAsync);
        group.MapGet("/trends", TrendsAsync);
        group.MapGet("/interventions", InterventionsAsync);
        return api;
    }

    private static async Task<IResult> ListCodesAsync(
        ListAttendanceCodesHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListAttendanceCodesQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListRegistersAsync(
        DateOnly? from,
        DateOnly? to,
        Guid? teachingGroupId,
        ListRegistersHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListRegistersQuery(from, to, teachingGroupId), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> OpenRegisterAsync(
        OpenRegisterRequest body,
        OpenRegisterHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new OpenRegisterCommand(body.TeachingGroupId, body.SessionDate, body.Session ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> GetRegisterAsync(
        Guid id,
        GetRegisterHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetRegisterQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> SaveRegisterAsync(
        Guid id,
        SaveRegisterRequest body,
        SaveRegisterHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var marks = (body.Marks ?? [])
            .Select(m => new SaveRegisterMark(m.PupilId, m.Code ?? string.Empty, m.Notes))
            .ToList();
        var result = await handler.HandleAsync(new SaveRegisterCommand(id, marks), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ReopenRegisterAsync(
        Guid id,
        ReopenRegisterHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ReopenRegisterCommand(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> AmendMarkAsync(
        Guid id,
        Guid pupilId,
        AmendMarkRequest body,
        AmendAttendanceMarkHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new AmendAttendanceMarkCommand(id, pupilId, body.Code ?? string.Empty, body.Notes),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> TrendsAsync(
        DateOnly? from,
        DateOnly? to,
        Guid? teachingGroupId,
        string? yearGroup,
        GetAttendanceTrendsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? end.AddDays(-90);
        var result = await handler.HandleAsync(
            new GetAttendanceTrendsQuery(start, end, teachingGroupId, yearGroup),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> InterventionsAsync(
        DateOnly? from,
        DateOnly? to,
        Guid? teachingGroupId,
        string? yearGroup,
        GetInterventionsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? end.AddDays(-90);
        var result = await handler.HandleAsync(
            new GetInterventionsQuery(start, end, teachingGroupId, yearGroup),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private sealed record OpenRegisterRequest(Guid TeachingGroupId, DateOnly SessionDate, string? Session);

    private sealed record SaveRegisterRequest(IReadOnlyList<SaveRegisterMarkRequest>? Marks);

    private sealed record SaveRegisterMarkRequest(Guid PupilId, string? Code, string? Notes);

    private sealed record AmendMarkRequest(string? Code, string? Notes);
}
