using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Progress;

namespace SchoolsNet.Api.Endpoints;

public static class ProgressEndpoints
{
    public static RouteGroupBuilder MapProgressEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/progress");
        group.MapGet("/", GetBoardAsync);
        group.MapPost("/records", RecordAsync);
        return api;
    }

    private static async Task<IResult> GetBoardAsync(
        string? academicYear,
        string? checkpoint,
        string? yearGroup,
        string? subject,
        GetProgressBoardHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetProgressBoardQuery(academicYear, checkpoint, yearGroup, subject),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> RecordAsync(
        RecordProgressCommand command,
        RecordProgressHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }
}
