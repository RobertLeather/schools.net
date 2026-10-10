using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Modules;

namespace SchoolsNet.Api.Endpoints;

public static class ModuleEndpoints
{
    public static RouteGroupBuilder MapModuleEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/modules", ListAsync);
        return api;
    }

    private static async Task<IResult> ListAsync(
        ListModulesHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListModulesQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }
}
