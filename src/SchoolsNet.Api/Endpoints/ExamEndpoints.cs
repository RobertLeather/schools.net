using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Exams;

namespace SchoolsNet.Api.Endpoints;

public static class ExamEndpoints
{
    public static RouteGroupBuilder MapExamEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/exams/entries");
        group.MapGet("/", ListAsync);
        group.MapPost("/", EnterAsync);
        group.MapPost("/result", ResultAsync);
        group.MapPost("/withdraw", WithdrawAsync);
        return api;
    }

    private static async Task<IResult> ListAsync(
        string? series,
        ListExamEntriesHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListExamEntriesQuery(series), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> EnterAsync(
        EnterExamCommand command,
        EnterExamHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ResultAsync(
        RecordExamResultCommand command,
        RecordExamResultHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> WithdrawAsync(
        WithdrawExamCommand command,
        WithdrawExamHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }
}
