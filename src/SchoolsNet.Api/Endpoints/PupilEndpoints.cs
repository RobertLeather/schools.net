using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.People;

namespace SchoolsNet.Api.Endpoints;

public static class PupilEndpoints
{
    public static RouteGroupBuilder MapPupilEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/pupils");

        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapGet("/{id:guid}/contacts", ListContactsAsync);
        group.MapPost("/{id:guid}/contacts", LinkContactAsync);

        return api;
    }

    private static async Task<IResult> ListAsync(
        ListPupilsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListPupilsQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateAsync(
        CreatePupilRequest body,
        CreatePupilHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreatePupilCommand(
                body.GivenName ?? string.Empty,
                body.FamilyName ?? string.Empty,
                body.PreferredName,
                body.DateOfBirth,
                body.Upn,
                body.YearGroup,
                body.RegistrationGroup,
                body.Status),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        GetPupilHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetPupilQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdatePupilRequest body,
        UpdatePupilHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new UpdatePupilCommand(
                id,
                body.GivenName ?? string.Empty,
                body.FamilyName ?? string.Empty,
                body.PreferredName,
                body.DateOfBirth,
                body.Upn,
                body.YearGroup,
                body.RegistrationGroup,
                body.SendFlags,
                body.SafeguardingNotes),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListContactsAsync(
        Guid id,
        ListPupilContactsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListPupilContactsQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> LinkContactAsync(
        Guid id,
        LinkContactRequest body,
        LinkContactToPupilHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new LinkContactToPupilCommand(
                id,
                body.ContactId,
                body.Relationship ?? string.Empty,
                body.Priority ?? 1,
                body.HasParentalResponsibility ?? false),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private sealed record CreatePupilRequest(
        string? GivenName,
        string? FamilyName,
        string? PreferredName,
        DateOnly? DateOfBirth,
        string? Upn,
        string? YearGroup,
        string? RegistrationGroup,
        string? Status);

    private sealed record UpdatePupilRequest(
        string? GivenName,
        string? FamilyName,
        string? PreferredName,
        DateOnly? DateOfBirth,
        string? Upn,
        string? YearGroup,
        string? RegistrationGroup,
        string? SendFlags,
        string? SafeguardingNotes);

    private sealed record LinkContactRequest(
        Guid ContactId,
        string? Relationship,
        int? Priority,
        bool? HasParentalResponsibility);
}
