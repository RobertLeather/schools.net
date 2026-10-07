using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Attendance;
using SchoolsNet.Application.Behaviour;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Safeguarding;

namespace SchoolsNet.Application.Safeguarding;

public sealed record CreateSendPlanCommand(
    Guid PupilId,
    string PlanType,
    string Summary,
    DateOnly? ReviewDate,
    string? Status);

public sealed class CreateSendPlanHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;
    private readonly ISendPlanRepository _plans;
    private readonly IAuditWriter _audit;

    public CreateSendPlanHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils,
        ISendPlanRepository plans,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
        _plans = plans;
        _audit = audit;
    }

    public async Task<Result<SendPlanDto>> HandleAsync(
        CreateSendPlanCommand command,
        CancellationToken cancellationToken = default)
    {
        var ready = RequestGuard.Ready(_currentTenant, _currentUser);
        if (ready is not null)
        {
            return Result.Failure<SendPlanDto>(ready.ErrorCode!, ready.ErrorMessage!);
        }

        if (!AccessPolicies.CanSeeProtectedFields(_currentUser.Roles))
        {
            return Result.Failure<SendPlanDto>(AppErrorCodes.Forbidden, "SEND records are restricted.");
        }

        var pupil = await _pupils.GetByIdAsync(command.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<SendPlanDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        SendPlan plan;
        try
        {
            plan = SendPlan.Create(
                command.PupilId,
                command.PlanType,
                command.Summary,
                command.ReviewDate,
                string.IsNullOrWhiteSpace(command.Status) ? ConcernStatuses.Open : command.Status);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<SendPlanDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _plans.AddAsync(plan, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "send.plan_created",
                "SendPlan",
                $"SEND plan recorded for pupil {pupil.Name.DisplayName}.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: plan.Id),
            cancellationToken);

        return Result.Success(SafeguardingMapper.ToDto(plan));
    }
}

public sealed record ListSendPlansQuery(Guid PupilId);

public sealed class ListSendPlansHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;
    private readonly ISendPlanRepository _plans;

    public ListSendPlansHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils,
        ISendPlanRepository plans)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
        _plans = plans;
    }

    public async Task<Result<IReadOnlyList<SendPlanDto>>> HandleAsync(
        ListSendPlansQuery query,
        CancellationToken cancellationToken = default)
    {
        var ready = RequestGuard.Ready(_currentTenant, _currentUser);
        if (ready is not null)
        {
            return Result.Failure<IReadOnlyList<SendPlanDto>>(ready.ErrorCode!, ready.ErrorMessage!);
        }

        if (!AccessPolicies.CanSeeProtectedFields(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<SendPlanDto>>(AppErrorCodes.Forbidden, "SEND records are restricted.");
        }

        var pupil = await _pupils.GetByIdAsync(query.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<IReadOnlyList<SendPlanDto>>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        var plans = await _plans.ListForPupilAsync(query.PupilId, cancellationToken);
        return Result.Success<IReadOnlyList<SendPlanDto>>(plans.Select(SafeguardingMapper.ToDto).ToList());
    }
}

public sealed record RecordSafeguardingConcernCommand(
    Guid PupilId,
    DateTimeOffset OccurredAt,
    string Category,
    string Notes,
    Guid? LinkedIncidentId);

public sealed class RecordSafeguardingConcernHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;
    private readonly ISafeguardingConcernRepository _concerns;
    private readonly IBehaviourIncidentRepository _incidents;
    private readonly IAuditWriter _audit;

    public RecordSafeguardingConcernHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils,
        ISafeguardingConcernRepository concerns,
        IBehaviourIncidentRepository incidents,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
        _concerns = concerns;
        _incidents = incidents;
        _audit = audit;
    }

    public async Task<Result<SafeguardingConcernDto>> HandleAsync(
        RecordSafeguardingConcernCommand command,
        CancellationToken cancellationToken = default)
    {
        var ready = RequestGuard.Ready(_currentTenant, _currentUser);
        if (ready is not null)
        {
            return Result.Failure<SafeguardingConcernDto>(ready.ErrorCode!, ready.ErrorMessage!);
        }

        if (!AccessPolicies.CanSeeProtectedFields(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<SafeguardingConcernDto>(
                AppErrorCodes.Forbidden,
                "Safeguarding records are restricted.");
        }

        var pupil = await _pupils.GetByIdAsync(command.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<SafeguardingConcernDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        if (command.LinkedIncidentId is Guid incidentId)
        {
            var incident = await _incidents.GetByIdAsync(incidentId, cancellationToken);
            if (incident is null)
            {
                return Result.Failure<SafeguardingConcernDto>(AppErrorCodes.NotFound, "Incident was not found.");
            }
        }

        SafeguardingConcern concern;
        try
        {
            concern = SafeguardingConcern.Record(
                command.PupilId,
                command.OccurredAt,
                command.Category,
                command.Notes,
                _currentUser.UserId.Value,
                command.LinkedIncidentId);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<SafeguardingConcernDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _concerns.AddAsync(concern, cancellationToken);

        if (command.LinkedIncidentId is Guid linkedId)
        {
            var incident = await _incidents.GetByIdAsync(linkedId, cancellationToken);
            if (incident is not null)
            {
                incident.LinkSafeguardingConcern(concern.Id);
                await _incidents.UpdateAsync(incident, cancellationToken);
            }
        }

        await _audit.WriteAsync(
            AuditEvent.Create(
                "safeguarding.concern_recorded",
                "SafeguardingConcern",
                $"Safeguarding concern recorded for pupil {pupil.Name.DisplayName}.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: concern.Id),
            cancellationToken);

        return Result.Success(SafeguardingMapper.ToDto(concern));
    }
}

public sealed record ListSafeguardingConcernsQuery(Guid PupilId);

public sealed class ListSafeguardingConcernsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;
    private readonly ISafeguardingConcernRepository _concerns;

    public ListSafeguardingConcernsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils,
        ISafeguardingConcernRepository concerns)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
        _concerns = concerns;
    }

    public async Task<Result<IReadOnlyList<SafeguardingConcernDto>>> HandleAsync(
        ListSafeguardingConcernsQuery query,
        CancellationToken cancellationToken = default)
    {
        var ready = RequestGuard.Ready(_currentTenant, _currentUser);
        if (ready is not null)
        {
            return Result.Failure<IReadOnlyList<SafeguardingConcernDto>>(ready.ErrorCode!, ready.ErrorMessage!);
        }

        if (!AccessPolicies.CanSeeProtectedFields(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<SafeguardingConcernDto>>(
                AppErrorCodes.Forbidden,
                "Safeguarding records are restricted.");
        }

        var pupil = await _pupils.GetByIdAsync(query.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<IReadOnlyList<SafeguardingConcernDto>>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        var concerns = await _concerns.ListForPupilAsync(query.PupilId, cancellationToken);
        return Result.Success<IReadOnlyList<SafeguardingConcernDto>>(concerns.Select(SafeguardingMapper.ToDto).ToList());
    }
}

public sealed record GetSafeguardingContextQuery(Guid PupilId);

public sealed class GetSafeguardingContextHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;
    private readonly ISendPlanRepository _plans;
    private readonly ISafeguardingConcernRepository _concerns;
    private readonly GetPupilAttendanceHandler _attendance;
    private readonly IBehaviourIncidentRepository _incidents;

    public GetSafeguardingContextHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils,
        ISendPlanRepository plans,
        ISafeguardingConcernRepository concerns,
        GetPupilAttendanceHandler attendance,
        IBehaviourIncidentRepository incidents)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
        _plans = plans;
        _concerns = concerns;
        _attendance = attendance;
        _incidents = incidents;
    }

    public async Task<Result<SafeguardingContextDto>> HandleAsync(
        GetSafeguardingContextQuery query,
        CancellationToken cancellationToken = default)
    {
        var ready = RequestGuard.Ready(_currentTenant, _currentUser);
        if (ready is not null)
        {
            return Result.Failure<SafeguardingContextDto>(ready.ErrorCode!, ready.ErrorMessage!);
        }

        if (!AccessPolicies.CanSeeProtectedFields(_currentUser.Roles))
        {
            return Result.Failure<SafeguardingContextDto>(
                AppErrorCodes.Forbidden,
                "Safeguarding records are restricted.");
        }

        var pupil = await _pupils.GetByIdAsync(query.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<SafeguardingContextDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        var plans = await _plans.ListForPupilAsync(query.PupilId, cancellationToken);
        var concerns = await _concerns.ListForPupilAsync(query.PupilId, cancellationToken);
        var attendance = await _attendance.HandleAsync(new GetPupilAttendanceQuery(query.PupilId, null, null), cancellationToken);
        if (!attendance.Succeeded || attendance.Value is null)
        {
            return Result.Failure<SafeguardingContextDto>(
                attendance.ErrorCode ?? AppErrorCodes.NotFound,
                attendance.ErrorMessage ?? "Attendance feed was not available.");
        }

        var incidents = await _incidents.ListAsync(null, null, null, null, query.PupilId, cancellationToken);
        var summaries = incidents
            .Take(20)
            .Select(i => new BehaviourIncidentSummaryDto(
                i.Id,
                i.OccurredAt,
                i.Location,
                i.Category,
                i.Status,
                i.Involvements.Select(_ => pupil.Name.DisplayName).ToList()))
            .ToList();

        return Result.Success(new SafeguardingContextDto(
            pupil.Id,
            pupil.Name.GivenName,
            pupil.Name.FamilyName,
            pupil.SendFlags,
            plans.Select(SafeguardingMapper.ToDto).ToList(),
            concerns.Select(SafeguardingMapper.ToDto).ToList(),
            attendance.Value,
            summaries));
    }
}

internal static class SafeguardingMapper
{
    public static SendPlanDto ToDto(SendPlan plan) =>
        new(plan.Id, plan.PupilId, plan.PlanType, plan.Summary, plan.Status, plan.ReviewDate);

    public static SafeguardingConcernDto ToDto(SafeguardingConcern concern) =>
        new(
            concern.Id,
            concern.PupilId,
            concern.OccurredAt,
            concern.Category,
            concern.Notes,
            concern.Status,
            concern.RecordedByUserId,
            concern.LinkedIncidentId);
}
