using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.People;

namespace SchoolsNet.Api.Endpoints;

public static class StaffEndpoints
{
    public static RouteGroupBuilder MapStaffEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/staff");

        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);

        return api;
    }

    private static async Task<IResult> ListAsync(
        ListStaffHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListStaffQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateAsync(
        CreateStaffRequest body,
        CreateStaffHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateStaffCommand(
                body.GivenName ?? string.Empty,
                body.FamilyName ?? string.Empty,
                body.PreferredName,
                body.Email,
                body.StaffCode,
                body.StartDate),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private sealed record CreateStaffRequest(
        string? GivenName,
        string? FamilyName,
        string? PreferredName,
        string? Email,
        string? StaffCode,
        DateOnly? StartDate);
}
