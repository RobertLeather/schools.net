using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Tracker;

namespace SchoolsNet.Api.Endpoints;

public static class RoleHomeEndpoints
{
    public static RouteGroupBuilder MapRoleHomeEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/home", GetAsync);
        return api;
    }

    private static async Task<IResult> GetAsync(
        GetRoleHomeHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetRoleHomeQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }
}
