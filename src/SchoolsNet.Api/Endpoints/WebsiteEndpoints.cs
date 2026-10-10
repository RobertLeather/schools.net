using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Website;

namespace SchoolsNet.Api.Endpoints;

public static class WebsiteEndpoints
{
    public static RouteGroupBuilder MapWebsiteEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/website");
        group.MapGet("/", GetAsync);
        group.MapGet("/public", GetPublicAsync);
        group.MapPut("/contact", UpdateContactAsync);
        group.MapPut("/publications/{requirementId}", SetPublicationAsync);
        group.MapPost("/pages", AddPageAsync);
        group.MapPut("/pages/{id:guid}", UpdatePageAsync);
        group.MapDelete("/pages/{id:guid}", DeletePageAsync);
        group.MapPost("/pages/{id:guid}/publish", PublishAsync);
        group.MapPost("/pages/{id:guid}/rows", AddRowAsync);
        group.MapPut("/pages/{id:guid}/rows/{rowId:guid}", ApplyTemplateAsync);
        group.MapDelete("/pages/{id:guid}/rows/{rowId:guid}", RemoveRowAsync);
        group.MapPost("/pages/{id:guid}/blocks", InsertBlockAsync);
        group.MapPut("/pages/{id:guid}/blocks/{blockId:guid}", UpdateBlockAsync);
        group.MapDelete("/pages/{id:guid}/blocks/{blockId:guid}", RemoveBlockAsync);
        return api;
    }

    private static async Task<IResult> GetAsync(
        GetSchoolWebsiteHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> GetPublicAsync(
        GetPublicSchoolWebsiteHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> UpdateContactAsync(
        UpdateWebsiteContactCommand command,
        UpdateWebsiteContactHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> SetPublicationAsync(
        string requirementId,
        PublicationLinkRequest body,
        SetWebsitePublicationLinkHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new SetWebsitePublicationLinkCommand(requirementId, body.Url), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> AddPageAsync(
        AddWebsitePageCommand command,
        AddWebsitePageHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> UpdatePageAsync(
        Guid id,
        UpdatePageRequest body,
        UpdateWebsitePageHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new UpdateWebsitePageCommand(id, body.Title ?? string.Empty, body.AudienceYearGroup, body.AudienceGroupId),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> DeletePageAsync(
        Guid id,
        DeleteWebsitePageHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteWebsitePageCommand(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> PublishAsync(
        Guid id,
        PublishPageRequest body,
        SetWebsitePagePublishedHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new SetWebsitePagePublishedCommand(id, body.IsPublished), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> AddRowAsync(
        Guid id,
        RowTemplateRequest body,
        AddWebsiteRowHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new AddWebsiteRowCommand(id, body.Template ?? string.Empty), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ApplyTemplateAsync(
        Guid id,
        Guid rowId,
        RowTemplateRequest body,
        ApplyWebsiteTemplateHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ApplyWebsiteTemplateCommand(id, rowId, body.Template ?? string.Empty), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> RemoveRowAsync(
        Guid id,
        Guid rowId,
        RemoveWebsiteRowHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new RemoveWebsiteRowCommand(id, rowId), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> InsertBlockAsync(
        Guid id,
        WebsiteBlockRequest body,
        InsertWebsiteBlockHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(ToCommand(id, body, blockId: null), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> UpdateBlockAsync(
        Guid id,
        Guid blockId,
        WebsiteBlockRequest body,
        UpdateWebsiteBlockHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(ToCommand(id, body, blockId), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> RemoveBlockAsync(
        Guid id,
        Guid blockId,
        RemoveWebsiteBlockHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new RemoveWebsiteBlockCommand(id, blockId), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static WebsiteBlockCommand ToCommand(Guid pageId, WebsiteBlockRequest body, Guid? blockId) =>
        new(
            pageId,
            body.RowId,
            body.ColumnIndex,
            blockId,
            body.Type ?? string.Empty,
            body.Text,
            body.AltText,
            body.Url,
            body.Heading,
            body.Headers,
            body.TableRows,
            body.LinkedPageId,
            body.OnDate,
            body.Year,
            body.Month,
            body.AudienceYearGroup,
            body.AudienceGroupId,
            body.LinkAsSubPage);

    private sealed record PublicationLinkRequest(string? Url);

    private sealed record UpdatePageRequest(string? Title, string? AudienceYearGroup, Guid? AudienceGroupId);

    private sealed record PublishPageRequest(bool IsPublished);

    private sealed record RowTemplateRequest(string? Template);

    private sealed record WebsiteBlockRequest(
        Guid? RowId,
        int ColumnIndex,
        string? Type,
        string? Text,
        string? AltText,
        string? Url,
        string? Heading,
        IReadOnlyList<string>? Headers,
        IReadOnlyList<IReadOnlyList<string>>? TableRows,
        Guid? LinkedPageId,
        DateOnly? OnDate,
        int? Year,
        int? Month,
        string? AudienceYearGroup,
        Guid? AudienceGroupId,
        bool LinkAsSubPage);
}
