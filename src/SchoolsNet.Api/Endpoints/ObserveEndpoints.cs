using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Observe;

namespace SchoolsNet.Api.Endpoints;

public static class ObserveEndpoints
{
    public static RouteGroupBuilder MapObserveEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/observe");
        group.MapGet("/priorities", ListPrioritiesAsync);
        group.MapPost("/priorities", OpenPriorityAsync);
        group.MapGet("/observations", ListObservationsAsync);
        group.MapPost("/observations", RecordObservationAsync);
        return api;
    }

    private static async Task<IResult> ListPrioritiesAsync(
        string? academicYear,
        ListImprovementPrioritiesHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListImprovementPrioritiesQuery(academicYear), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> OpenPriorityAsync(
        OpenImprovementPriorityCommand command,
        OpenImprovementPriorityHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListObservationsAsync(
        Guid? improvementPriorityId,
        ListLessonObservationsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListLessonObservationsQuery(improvementPriorityId), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> RecordObservationAsync(
        RecordLessonObservationCommand command,
        RecordLessonObservationHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }
}
