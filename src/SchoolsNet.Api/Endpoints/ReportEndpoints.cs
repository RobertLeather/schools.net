using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Reporting;

namespace SchoolsNet.Api.Endpoints;

public static class ReportEndpoints
{
    public static RouteGroupBuilder MapReportEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/reports");
        group.MapGet("/", ListAsync);
        group.MapGet("/runs", ListRunsAsync);
        group.MapGet("/{reportId}/run", RunAsync);
        group.MapGet("/{reportId}/export", ExportAsync);
        return api;
    }

    private static async Task<IResult> ListAsync(
        ListReportsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListReportsQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListRunsAsync(
        int? take,
        ListRecentReportRunsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListRecentReportRunsQuery(take ?? 20), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> RunAsync(
        string reportId,
        DateOnly? from,
        DateOnly? to,
        RunReportHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? end.AddDays(-90);
        var result = await handler.HandleAsync(new RunReportQuery(reportId, start, end), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ExportAsync(
        string reportId,
        DateOnly? from,
        DateOnly? to,
        string? format,
        ExportReportHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? end.AddDays(-90);
        var result = await handler.HandleAsync(
            new ExportReportQuery(reportId, start, end, format ?? "csv"),
            cancellationToken);
        if (!result.Succeeded)
        {
            return ApiResults.FromFailure(
                localizer,
                result.ErrorCode ?? "validation.failed",
                ApiResults.MapStatus(result.ErrorCode));
        }

        var file = result.Value!;
        return Results.File(file.Content, file.ContentType, file.FileName);
    }
}
