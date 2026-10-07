using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Behaviour;

namespace SchoolsNet.Api.Endpoints;

public static class BehaviourEndpoints
{
    public static RouteGroupBuilder MapBehaviourEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/behaviour/incidents");
        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapPost("/{id:guid}/outcomes", RecordOutcomeAsync);
        return api;
    }

    private static async Task<IResult> ListAsync(
        DateOnly? from,
        DateOnly? to,
        string? category,
        string? status,
        Guid? pupilId,
        ListIncidentsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ListIncidentsQuery(from, to, category, status, pupilId),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateAsync(
        LogIncidentRequest body,
        LogIncidentHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var involvements = (body.Involvements ?? [])
            .Select(i => new InvolvementInput(i.PupilId, i.Role ?? "subject"))
            .ToList();
        var result = await handler.HandleAsync(
            new LogIncidentCommand(
                body.OccurredAt ?? DateTimeOffset.UtcNow,
                body.Location ?? string.Empty,
                body.Category ?? string.Empty,
                body.Description ?? string.Empty,
                involvements),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        GetIncidentHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetIncidentQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateIncidentRequest body,
        UpdateIncidentHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new UpdateIncidentCommand(
                id,
                body.OccurredAt ?? DateTimeOffset.UtcNow,
                body.Location ?? string.Empty,
                body.Category ?? string.Empty,
                body.Description ?? string.Empty,
                body.Status),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> RecordOutcomeAsync(
        Guid id,
        RecordOutcomeRequest body,
        RecordOutcomeHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new RecordOutcomeCommand(id, body.Action ?? string.Empty, body.Sanction, body.Notes),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private sealed record LogIncidentRequest(
        DateTimeOffset? OccurredAt,
        string? Location,
        string? Category,
        string? Description,
        IReadOnlyList<InvolvementRequest>? Involvements);

    private sealed record InvolvementRequest(Guid PupilId, string? Role);

    private sealed record UpdateIncidentRequest(
        DateTimeOffset? OccurredAt,
        string? Location,
        string? Category,
        string? Description,
        string? Status);

    private sealed record RecordOutcomeRequest(string? Action, string? Sanction, string? Notes);
}
