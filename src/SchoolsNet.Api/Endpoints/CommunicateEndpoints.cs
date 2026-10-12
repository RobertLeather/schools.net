using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Communicate;

namespace SchoolsNet.Api.Endpoints;

public static class CommunicateEndpoints
{
    public static RouteGroupBuilder MapCommunicateEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/communicate");
        group.MapGet("/audiences", AudiencesAsync);
        group.MapGet("/preview", PreviewAsync);
        group.MapGet("/messages", ListMessagesAsync);
        group.MapPost("/messages", SendAsync);
        group.MapGet("/lists", ListListsAsync);
        group.MapPost("/lists", CreateListAsync);
        return api;
    }

    private static async Task<IResult> AudiencesAsync(
        ListCommunicationAudiencesHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListCommunicationAudiencesQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> PreviewAsync(
        string audienceType,
        string audienceKey,
        string channel,
        PreviewAudienceHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new PreviewAudienceQuery(audienceType, audienceKey, channel), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListMessagesAsync(
        ListCommunicationMessagesHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListCommunicationMessagesQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> SendAsync(
        SendCommunicationCommand command,
        SendCommunicationHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ListListsAsync(
        ListCustomListsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListCustomListsQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateListAsync(
        CreateCustomListCommand command,
        CreateCustomListHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }
}
