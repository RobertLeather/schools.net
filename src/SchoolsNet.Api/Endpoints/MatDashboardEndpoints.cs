using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Mat;

namespace SchoolsNet.Api.Endpoints;

public static class MatDashboardEndpoints
{
    public static RouteGroupBuilder MapMatDashboardEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/mat");
        group.MapGet("/dashboard", GetAsync);
        return api;
    }

    private static async Task<IResult> GetAsync(
        GetMatDashboardHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMatDashboardQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }
}
