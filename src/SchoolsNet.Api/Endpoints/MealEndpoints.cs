using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Meals;

namespace SchoolsNet.Api.Endpoints;

public static class MealEndpoints
{
    public static RouteGroupBuilder MapMealEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/meals");
        group.MapGet("/choices", ListChoicesAsync);
        group.MapGet("/eligibility", ListEligibilityAsync);
        group.MapPut("/eligibility/{pupilId:guid}", UpsertEligibilityAsync);
        group.MapGet("/registers", ListRegistersAsync);
        group.MapPost("/registers", OpenRegisterAsync);
        group.MapGet("/registers/{id:guid}", GetRegisterAsync);
        group.MapPut("/registers/{id:guid}", SaveRegisterAsync);
        group.MapGet("/reports", ReportAsync);
        return api;
    }

    private static async Task<IResult> ListChoicesAsync(
        ListMealChoicesHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListMealChoicesQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListEligibilityAsync(
        ListMealEligibilityHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListMealEligibilityQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> UpsertEligibilityAsync(
        Guid pupilId,
        UpsertEligibilityRequest body,
        UpsertMealEligibilityHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new UpsertMealEligibilityCommand(
                pupilId,
                body.Status ?? string.Empty,
                body.DefaultChoice ?? string.Empty,
                body.EffectiveFrom,
                body.EffectiveTo,
                body.EvidenceNotes),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListRegistersAsync(
        DateOnly? from,
        DateOnly? to,
        ListMealRegistersHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListMealRegistersQuery(from, to), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> OpenRegisterAsync(
        OpenMealRegisterRequest body,
        OpenMealRegisterHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new OpenMealRegisterCommand(body.ServiceDate), cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> GetRegisterAsync(
        Guid id,
        GetMealRegisterHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMealRegisterQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> SaveRegisterAsync(
        Guid id,
        SaveMealRegisterRequest body,
        SaveMealRegisterHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var choices = (body.Choices ?? [])
            .Select(c => new SaveMealChoice(c.PupilId, c.Choice ?? string.Empty, c.Notes))
            .ToList();
        var result = await handler.HandleAsync(new SaveMealRegisterCommand(id, choices), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ReportAsync(
        DateOnly? from,
        DateOnly? to,
        GetMealReportHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? end.AddDays(-14);
        var result = await handler.HandleAsync(new GetMealReportQuery(start, end), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private sealed record UpsertEligibilityRequest(
        string? Status,
        string? DefaultChoice,
        DateOnly EffectiveFrom,
        DateOnly? EffectiveTo,
        string? EvidenceNotes);

    private sealed record OpenMealRegisterRequest(DateOnly ServiceDate);

    private sealed record SaveMealRegisterRequest(IReadOnlyList<SaveMealChoiceRequest>? Choices);

    private sealed record SaveMealChoiceRequest(Guid PupilId, string? Choice, string? Notes);
}
