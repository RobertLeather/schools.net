using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Safeguarding;

namespace SchoolsNet.Application.Behaviour;

public sealed record InvolvementInput(Guid PupilId, string Role);

public sealed record LogIncidentCommand(
    DateTimeOffset OccurredAt,
    string Location,
    string Category,
    string Description,
    IReadOnlyList<InvolvementInput> Involvements);

public sealed class LogIncidentHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IBehaviourIncidentRepository _incidents;
    private readonly IPupilRepository _pupils;
    private readonly ISendPlanRepository _sendPlans;
    private readonly IAuditWriter _audit;

    public LogIncidentHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IBehaviourIncidentRepository incidents,
        IPupilRepository pupils,
        ISendPlanRepository sendPlans,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _incidents = incidents;
        _pupils = pupils;
        _sendPlans = sendPlans;
        _audit = audit;
    }

    public async Task<Result<BehaviourIncidentDto>> HandleAsync(
        LogIncidentCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.BehaviourAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<BehaviourIncidentDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanLogBehaviour(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<BehaviourIncidentDto>(AppErrorCodes.Forbidden, "Not permitted to log behaviour incidents.");
        }

        if (command.Involvements is null || command.Involvements.Count == 0)
        {
            return Result.Failure<BehaviourIncidentDto>(AppErrorCodes.ValidationFailed, "At least one pupil must be involved.");
        }

        foreach (var involvement in command.Involvements)
        {
            var pupil = await _pupils.GetByIdAsync(involvement.PupilId, cancellationToken);
            if (pupil is null || pupil.IsDeleted)
            {
                return Result.Failure<BehaviourIncidentDto>(AppErrorCodes.NotFound, "Pupil was not found.");
            }
        }

        BehaviourIncident incident;
        try
        {
            incident = BehaviourIncident.Log(
                command.OccurredAt,
                command.Location,
                command.Category,
                command.Description,
                _currentUser.UserId.Value,
                command.Involvements.Select(i => (i.PupilId, i.Role)).ToList());
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<BehaviourIncidentDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _incidents.AddAsync(incident, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "behaviour.incident_logged",
                "BehaviourIncident",
                $"Behaviour incident logged ({incident.Category}).",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: incident.Id),
            cancellationToken);

        return Result.Success(await BehaviourMapper.MapAsync(
            incident,
            _pupils,
            _sendPlans,
            _currentUser.Roles,
            cancellationToken));
    }
}

public sealed record GetIncidentQuery(Guid IncidentId);

public sealed class GetIncidentHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IBehaviourIncidentRepository _incidents;
    private readonly IPupilRepository _pupils;
    private readonly ISendPlanRepository _sendPlans;

    public GetIncidentHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IBehaviourIncidentRepository incidents,
        IPupilRepository pupils,
        ISendPlanRepository sendPlans)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _incidents = incidents;
        _pupils = pupils;
        _sendPlans = sendPlans;
    }

    public async Task<Result<BehaviourIncidentDto>> HandleAsync(
        GetIncidentQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.BehaviourAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<BehaviourIncidentDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var incident = await _incidents.GetByIdAsync(query.IncidentId, cancellationToken);
        if (incident is null)
        {
            return Result.Failure<BehaviourIncidentDto>(AppErrorCodes.NotFound, "Incident was not found.");
        }

        return Result.Success(await BehaviourMapper.MapAsync(
            incident,
            _pupils,
            _sendPlans,
            _currentUser.Roles,
            cancellationToken));
    }
}

public sealed record ListIncidentsQuery(DateOnly? From, DateOnly? To, string? Category, string? Status, Guid? PupilId);

public sealed class ListIncidentsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IBehaviourIncidentRepository _incidents;
    private readonly IPupilRepository _pupils;

    public ListIncidentsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IBehaviourIncidentRepository incidents,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _incidents = incidents;
        _pupils = pupils;
    }

    public async Task<Result<IReadOnlyList<BehaviourIncidentSummaryDto>>> HandleAsync(
        ListIncidentsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.BehaviourAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<BehaviourIncidentSummaryDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var incidents = await _incidents.ListAsync(
            query.From,
            query.To,
            query.Category,
            query.Status,
            query.PupilId,
            cancellationToken);
        var pupilIds = incidents.SelectMany(i => i.Involvements.Select(v => v.PupilId)).Distinct().ToList();
        var pupils = (await _pupils.ListByIdsAsync(pupilIds, cancellationToken)).ToDictionary(p => p.Id);

        var dtos = incidents.Select(i => new BehaviourIncidentSummaryDto(
            i.Id,
            i.OccurredAt,
            i.Location,
            i.Category,
            i.Status,
            i.Involvements
                .Select(v => pupils.TryGetValue(v.PupilId, out var pupil) ? pupil.Name.DisplayName : v.PupilId.ToString())
                .ToList())).ToList();

        return Result.Success<IReadOnlyList<BehaviourIncidentSummaryDto>>(dtos);
    }
}

public sealed record UpdateIncidentCommand(
    Guid IncidentId,
    DateTimeOffset OccurredAt,
    string Location,
    string Category,
    string Description,
    string? Status);

public sealed class UpdateIncidentHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IBehaviourIncidentRepository _incidents;
    private readonly IPupilRepository _pupils;
    private readonly ISendPlanRepository _sendPlans;
    private readonly IAuditWriter _audit;

    public UpdateIncidentHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IBehaviourIncidentRepository incidents,
        IPupilRepository pupils,
        ISendPlanRepository sendPlans,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _incidents = incidents;
        _pupils = pupils;
        _sendPlans = sendPlans;
        _audit = audit;
    }

    public async Task<Result<BehaviourIncidentDto>> HandleAsync(
        UpdateIncidentCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.BehaviourAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<BehaviourIncidentDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanLogBehaviour(_currentUser.Roles))
        {
            return Result.Failure<BehaviourIncidentDto>(AppErrorCodes.Forbidden, "Not permitted to update behaviour incidents.");
        }

        var incident = await _incidents.GetByIdAsync(command.IncidentId, cancellationToken);
        if (incident is null)
        {
            return Result.Failure<BehaviourIncidentDto>(AppErrorCodes.NotFound, "Incident was not found.");
        }

        try
        {
            incident.UpdateDetails(command.OccurredAt, command.Location, command.Category, command.Description);
            if (string.Equals(command.Status, IncidentStatuses.Closed, StringComparison.OrdinalIgnoreCase))
            {
                incident.Close();
            }
            else if (string.Equals(command.Status, IncidentStatuses.Open, StringComparison.OrdinalIgnoreCase))
            {
                incident.Reopen();
            }
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<BehaviourIncidentDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _incidents.UpdateAsync(incident, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "behaviour.incident_updated",
                "BehaviourIncident",
                "Behaviour incident updated.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: incident.Id),
            cancellationToken);

        return Result.Success(await BehaviourMapper.MapAsync(
            incident,
            _pupils,
            _sendPlans,
            _currentUser.Roles,
            cancellationToken));
    }
}

public sealed record RecordOutcomeCommand(Guid IncidentId, string Action, string? Sanction, string? Notes);

public sealed class RecordOutcomeHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IBehaviourIncidentRepository _incidents;
    private readonly IPupilRepository _pupils;
    private readonly ISendPlanRepository _sendPlans;
    private readonly IAuditWriter _audit;

    public RecordOutcomeHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IBehaviourIncidentRepository incidents,
        IPupilRepository pupils,
        ISendPlanRepository sendPlans,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _incidents = incidents;
        _pupils = pupils;
        _sendPlans = sendPlans;
        _audit = audit;
    }

    public async Task<Result<BehaviourIncidentDto>> HandleAsync(
        RecordOutcomeCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.BehaviourAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<BehaviourIncidentDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanLogBehaviour(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<BehaviourIncidentDto>(AppErrorCodes.Forbidden, "Not permitted to record outcomes.");
        }

        var incident = await _incidents.GetByIdAsync(command.IncidentId, cancellationToken);
        if (incident is null)
        {
            return Result.Failure<BehaviourIncidentDto>(AppErrorCodes.NotFound, "Incident was not found.");
        }

        try
        {
            incident.RecordOutcome(command.Action, _currentUser.UserId.Value, command.Sanction, command.Notes);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<BehaviourIncidentDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _incidents.UpdateAsync(incident, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "behaviour.outcome_recorded",
                "BehaviourIncident",
                "Behaviour outcome recorded.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: incident.Id),
            cancellationToken);

        return Result.Success(await BehaviourMapper.MapAsync(
            incident,
            _pupils,
            _sendPlans,
            _currentUser.Roles,
            cancellationToken));
    }
}

public sealed record GetPupilBehaviourTimelineQuery(
    Guid PupilId,
    DateOnly? From,
    DateOnly? To,
    string? Category,
    string? Status);

public sealed class GetPupilBehaviourTimelineHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IBehaviourIncidentRepository _incidents;
    private readonly IPupilRepository _pupils;
    private readonly ISendPlanRepository _sendPlans;

    public GetPupilBehaviourTimelineHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IBehaviourIncidentRepository incidents,
        IPupilRepository pupils,
        ISendPlanRepository sendPlans)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _incidents = incidents;
        _pupils = pupils;
        _sendPlans = sendPlans;
    }

    public async Task<Result<PupilBehaviourTimelineDto>> HandleAsync(
        GetPupilBehaviourTimelineQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.BehaviourAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<PupilBehaviourTimelineDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var pupil = await _pupils.GetByIdAsync(query.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<PupilBehaviourTimelineDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        var incidents = await _incidents.ListAsync(
            query.From,
            query.To,
            query.Category,
            query.Status,
            query.PupilId,
            cancellationToken);

        var dtos = new List<BehaviourIncidentDto>(incidents.Count);
        foreach (var incident in incidents)
        {
            dtos.Add(await BehaviourMapper.MapAsync(
                incident,
                _pupils,
                _sendPlans,
                _currentUser.Roles,
                cancellationToken));
        }

        var sendFlags = AccessPolicies.CanSeeProtectedFields(_currentUser.Roles) ? pupil.SendFlags : null;
        return Result.Success(new PupilBehaviourTimelineDto(pupil.Id, sendFlags, dtos));
    }
}

internal static class BehaviourMapper
{
    public static async Task<BehaviourIncidentDto> MapAsync(
        BehaviourIncident incident,
        IPupilRepository pupils,
        ISendPlanRepository sendPlans,
        IEnumerable<string> roles,
        CancellationToken cancellationToken)
    {
        var pupilIds = incident.Involvements.Select(i => i.PupilId).Distinct().ToList();
        var pupilList = await pupils.ListByIdsAsync(pupilIds, cancellationToken);
        var byId = pupilList.ToDictionary(p => p.Id);
        var canSeeProtected = AccessPolicies.CanSeeProtectedFields(roles);

        string? sendFlags = null;
        var planSummaries = new List<string>();
        if (canSeeProtected)
        {
            sendFlags = string.Join(
                "; ",
                pupilList.Select(p => p.SendFlags).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
            if (string.IsNullOrWhiteSpace(sendFlags))
            {
                sendFlags = null;
            }

            foreach (var pupilId in pupilIds)
            {
                var plans = await sendPlans.ListForPupilAsync(pupilId, cancellationToken);
                planSummaries.AddRange(plans.Where(p => p.Status != ConcernStatuses.Closed).Select(p => p.Summary));
            }
        }

        return new BehaviourIncidentDto(
            incident.Id,
            incident.OccurredAt,
            incident.Location,
            incident.Category,
            incident.Description,
            incident.Status,
            incident.RecordedByUserId,
            incident.LinkedSafeguardingConcernId,
            incident.Involvements.Select(i =>
            {
                byId.TryGetValue(i.PupilId, out var pupil);
                return new InvolvementDto(
                    i.PupilId,
                    pupil?.Name.GivenName ?? string.Empty,
                    pupil?.Name.FamilyName ?? string.Empty,
                    i.Role);
            }).ToList(),
            incident.Outcomes.Select(o => new BehaviourOutcomeDto(
                o.Id,
                o.Action,
                o.Sanction,
                o.Notes,
                o.RecordedByUserId,
                o.RecordedAt)).ToList(),
            sendFlags,
            planSummaries);
    }
}
