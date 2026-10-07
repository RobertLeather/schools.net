using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Organisation;

public sealed record ListTeachingGroupsQuery;

public sealed class ListTeachingGroupsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ITeachingGroupRepository _groups;

    public ListTeachingGroupsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ITeachingGroupRepository groups)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _groups = groups;
    }

    public async Task<Result<IReadOnlyList<TeachingGroupDto>>> HandleAsync(
        ListTeachingGroupsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<TeachingGroupDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var groups = await _groups.ListAsync(cancellationToken);
        var dtos = new List<TeachingGroupDto>(groups.Count);
        foreach (var group in groups)
        {
            var members = await _groups.ListMembershipsAsync(group.Id, cancellationToken);
            dtos.Add(new TeachingGroupDto(
                group.Id,
                group.Name,
                group.Code,
                group.YearGroup,
                group.GroupType,
                members.Count));
        }

        return Result.Success<IReadOnlyList<TeachingGroupDto>>(dtos);
    }
}

public sealed record GetTeachingGroupQuery(Guid GroupId);

public sealed class GetTeachingGroupHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;

    public GetTeachingGroupHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ITeachingGroupRepository groups,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _groups = groups;
        _pupils = pupils;
    }

    public async Task<Result<TeachingGroupDetailDto>> HandleAsync(
        GetTeachingGroupQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<TeachingGroupDetailDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var group = await _groups.GetByIdAsync(query.GroupId, cancellationToken);
        if (group is null)
        {
            return Result.Failure<TeachingGroupDetailDto>(AppErrorCodes.NotFound, "Teaching group was not found.");
        }

        var memberships = await _groups.ListMembershipsAsync(group.Id, cancellationToken);
        var pupils = await _pupils.ListByIdsAsync(memberships.Select(m => m.PupilId), cancellationToken);
        var byId = pupils.ToDictionary(p => p.Id);
        var members = memberships
            .Select(m => byId.TryGetValue(m.PupilId, out var pupil)
                ? new GroupMemberDto(
                    pupil.Id,
                    pupil.Name.GivenName,
                    pupil.Name.FamilyName,
                    pupil.YearGroup,
                    pupil.RegistrationGroup)
                : null)
            .Where(m => m is not null)
            .Cast<GroupMemberDto>()
            .OrderBy(m => m.FamilyName)
            .ThenBy(m => m.GivenName)
            .ToList();

        return Result.Success(new TeachingGroupDetailDto(
            group.Id,
            group.Name,
            group.Code,
            group.YearGroup,
            group.GroupType,
            members));
    }
}

public sealed record CreateTeachingGroupCommand(string Name, string Code, string GroupType, string? YearGroup);

public sealed class CreateTeachingGroupHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ITeachingGroupRepository _groups;
    private readonly IAuditWriter _audit;

    public CreateTeachingGroupHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ITeachingGroupRepository groups,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _groups = groups;
        _audit = audit;
    }

    public async Task<Result<TeachingGroupDto>> HandleAsync(
        CreateTeachingGroupCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<TeachingGroupDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTakeRegister(_currentUser.Roles))
        {
            return Result.Failure<TeachingGroupDto>(AppErrorCodes.Forbidden, "Not permitted to manage groups.");
        }

        TeachingGroup group;
        try
        {
            group = TeachingGroup.Create(command.Name, command.Code, command.GroupType, command.YearGroup);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<TeachingGroupDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _groups.AddAsync(group, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "group.created",
                "TeachingGroup",
                $"Group {group.Name} created.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: group.Id),
            cancellationToken);

        return Result.Success(new TeachingGroupDto(
            group.Id,
            group.Name,
            group.Code,
            group.YearGroup,
            group.GroupType,
            0));
    }
}

public sealed record AddGroupMemberCommand(Guid GroupId, Guid PupilId);

public sealed class AddGroupMemberHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public AddGroupMemberHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ITeachingGroupRepository groups,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _groups = groups;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<GroupMemberDto>> HandleAsync(
        AddGroupMemberCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<GroupMemberDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTakeRegister(_currentUser.Roles))
        {
            return Result.Failure<GroupMemberDto>(AppErrorCodes.Forbidden, "Not permitted to manage groups.");
        }

        var group = await _groups.GetByIdAsync(command.GroupId, cancellationToken);
        if (group is null)
        {
            return Result.Failure<GroupMemberDto>(AppErrorCodes.NotFound, "Teaching group was not found.");
        }

        var pupil = await _pupils.GetByIdAsync(command.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<GroupMemberDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        var existing = await _groups.ListMembershipsAsync(group.Id, cancellationToken);
        if (existing.Any(m => m.PupilId == pupil.Id))
        {
            return Result.Failure<GroupMemberDto>(AppErrorCodes.Conflict, "Pupil is already in this group.");
        }

        GroupMembership membership;
        try
        {
            membership = group.AddMember(pupil.Id);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<GroupMemberDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _groups.AddMembershipAsync(membership, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "group.member_added",
                "TeachingGroup",
                $"Pupil {pupil.Name.DisplayName} added to {group.Name}.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: group.Id),
            cancellationToken);

        return Result.Success(new GroupMemberDto(
            pupil.Id,
            pupil.Name.GivenName,
            pupil.Name.FamilyName,
            pupil.YearGroup,
            pupil.RegistrationGroup));
    }
}

