using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Assessments;

namespace SchoolsNet.Api.Endpoints;

public static class AssessmentEndpoints
{
    public static RouteGroupBuilder MapAssessmentEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/assessments");
        group.MapGet("", ListAsync);
        group.MapPost("", RecordAsync);
        group.MapGet("/submissions", ListSubmissionsAsync);
        group.MapPost("/submissions", CreateSubmissionAsync);
        group.MapGet("/submissions/{id:guid}", GetSubmissionAsync);
        group.MapPost("/submissions/{id:guid}/submit", SubmitAsync);
        return api;
    }

    private static async Task<IResult> ListAsync(
        Guid? pupilId,
        string? assessmentType,
        string? academicYear,
        ListStatutoryAssessmentsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ListStatutoryAssessmentsQuery(pupilId, assessmentType, academicYear),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> RecordAsync(
        RecordAssessmentRequest body,
        RecordStatutoryAssessmentHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new RecordStatutoryAssessmentCommand(
                body.PupilId,
                body.AssessmentType ?? string.Empty,
                body.Subject ?? string.Empty,
                body.AcademicYear ?? string.Empty,
                body.Result ?? string.Empty,
                body.ResultDate),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> ListSubmissionsAsync(
        ListAssessmentSubmissionsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListAssessmentSubmissionsQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateSubmissionAsync(
        CreateSubmissionRequest body,
        CreateAssessmentSubmissionHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateAssessmentSubmissionCommand(
                body.AssessmentType ?? string.Empty,
                body.AcademicYear ?? string.Empty,
                body.ResultIds ?? []),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> GetSubmissionAsync(
        Guid id,
        GetAssessmentSubmissionHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetAssessmentSubmissionQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> SubmitAsync(
        Guid id,
        SubmitAssessmentHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new SubmitAssessmentCommand(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private sealed record RecordAssessmentRequest(
        Guid PupilId,
        string? AssessmentType,
        string? Subject,
        string? AcademicYear,
        string? Result,
        DateOnly ResultDate);

    private sealed record CreateSubmissionRequest(
        string? AssessmentType,
        string? AcademicYear,
        IReadOnlyList<Guid>? ResultIds);
}
