using Microsoft.Extensions.Localization;
using SchoolsNet.Api.Http;
using SchoolsNet.Api.Resources;
using SchoolsNet.Application.Organisation;

namespace SchoolsNet.Api.Endpoints;

public static class GroupEndpoints
{
    public static RouteGroupBuilder MapGroupEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/groups");
        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/{id:guid}/members", AddMemberAsync);
        return api;
    }

    private static async Task<IResult> ListAsync(
        ListTeachingGroupsHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListTeachingGroupsQuery(), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> CreateAsync(
        CreateGroupRequest body,
        CreateTeachingGroupHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateTeachingGroupCommand(
                body.Name ?? string.Empty,
                body.Code ?? string.Empty,
                body.GroupType ?? string.Empty,
                body.YearGroup),
            cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        GetTeachingGroupHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetTeachingGroupQuery(id), cancellationToken);
        return ApiResults.FromResult(localizer, result);
    }

    private static async Task<IResult> AddMemberAsync(
        Guid id,
        AddGroupMemberRequest body,
        AddGroupMemberHandler handler,
        IStringLocalizer<ApiMessages> localizer,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new AddGroupMemberCommand(id, body.PupilId), cancellationToken);
        return ApiResults.FromResult(localizer, result, StatusCodes.Status201Created);
    }

    private sealed record CreateGroupRequest(string? Name, string? Code, string? GroupType, string? YearGroup);

    private sealed record AddGroupMemberRequest(Guid PupilId);
}
