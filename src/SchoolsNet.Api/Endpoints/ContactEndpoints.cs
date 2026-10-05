using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.People;

namespace SchoolsNet.Api.Endpoints;

public static class ContactEndpoints
{
    public static RouteGroupBuilder MapContactEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/contacts", CreateAsync);
        return api;
    }

    private static async Task<IResult> CreateAsync(
        CreateContactRequest body,
        CreateContactHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateContactCommand(
                body.GivenName ?? string.Empty,
                body.FamilyName ?? string.Empty,
                body.PreferredName,
                body.Email,
                body.Phone),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private sealed record CreateContactRequest(
        string? GivenName,
        string? FamilyName,
        string? PreferredName,
        string? Email,
        string? Phone);
}
