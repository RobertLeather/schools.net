using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Transfers;

namespace SchoolsNet.Api.Endpoints;

public static class TransferEndpoints
{
    public static RouteGroupBuilder MapTransferEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/transfers");
        group.MapPost("/ctf/export", ExportAsync);
        group.MapGet("/ctf/exports", ListExportsAsync);
        group.MapGet("/ctf/exports/{id:guid}", GetExportAsync);
        group.MapPost("/ctf/import", ImportAsync);
        group.MapGet("/ctf/imports", ListImportsAsync);
        group.MapGet("/ctf/imports/{id:guid}", GetImportAsync);
        group.MapPost("/ctf/imports/{id:guid}/conflicts/{conflictId:guid}/resolve", ResolveAsync);
        group.MapPost("/s2s", SendS2SAsync);
        group.MapGet("/s2s", ListS2SAsync);
        return api;
    }

    private static async Task<IResult> ExportAsync(
        ExportCtfRequest body,
        ExportCtfHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ExportCtfCommand(body.PupilIds ?? [], body.AcademicYear ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> ListExportsAsync(
        ListCtfExportsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListCtfExportsQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> GetExportAsync(
        Guid id,
        GetCtfExportHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetCtfExportQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ImportAsync(
        ImportCtfRequest body,
        ImportCtfHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ImportCtfCommand(body.FileName ?? "import.xml", body.Xml ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> ListImportsAsync(
        ListCtfImportsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListCtfImportsQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> GetImportAsync(
        Guid id,
        GetCtfImportHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetCtfImportQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> ResolveAsync(
        Guid id,
        Guid conflictId,
        ResolveConflictRequest body,
        ResolveCtfConflictHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ResolveCtfConflictCommand(id, conflictId, body.Resolution ?? string.Empty),
            cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> SendS2SAsync(
        SendS2SRequest body,
        SendS2SHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new SendS2SCommand(body.CtfExportId), cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> ListS2SAsync(
        ListS2STransfersHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListS2STransfersQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private sealed record ExportCtfRequest(IReadOnlyList<Guid>? PupilIds, string? AcademicYear);

    private sealed record ImportCtfRequest(string? FileName, string? Xml);

    private sealed record ResolveConflictRequest(string? Resolution);

    private sealed record SendS2SRequest(Guid CtfExportId);
}
