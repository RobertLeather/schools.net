using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Events;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Events;

public sealed record ListSchoolEventsQuery;

public sealed class ListSchoolEventsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ISchoolEventRepository _events;
    private readonly IPupilRepository _pupils;

    public ListSchoolEventsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ISchoolEventRepository events,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _events = events;
        _pupils = pupils;
    }

    public async Task<Result<IReadOnlyList<SchoolEventDto>>> HandleAsync(
        ListSchoolEventsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.EventsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<SchoolEventDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewEvents(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<SchoolEventDto>>(AppErrorCodes.Forbidden, "Not permitted to view events.");
        }

        var events = await _events.ListAsync(cancellationToken);
        var pupilIds = events.SelectMany(e => e.Assignments.Select(a => a.PupilId)).Distinct().ToList();
        var pupils = (await _pupils.ListByIdsAsync(pupilIds, cancellationToken)).ToDictionary(p => p.Id);
        return Result.Success<IReadOnlyList<SchoolEventDto>>(
            events.Select(e => EventMapper.ToDto(e, pupils)).ToList());
    }
}

public sealed class CreateSchoolEventHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ISchoolEventRepository _events;
    private readonly IAuditWriter _audit;

    public CreateSchoolEventHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ISchoolEventRepository events,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _events = events;
        _audit = audit;
    }

    public async Task<Result<SchoolEventDto>> HandleAsync(
        CreateSchoolEventCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.EventsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<SchoolEventDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageEvents(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.Forbidden, "Not permitted to create events.");
        }

        try
        {
            var schoolEvent = SchoolEvent.Create(
                command.Title,
                command.EventType,
                command.StartsAt,
                command.EndsAt,
                command.Location,
                _currentUser.UserId.Value);
            await _events.AddAsync(schoolEvent, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "events.create",
                    "SchoolEvent",
                    $"Created {schoolEvent.EventType} {schoolEvent.Title}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    schoolEvent.Id),
                cancellationToken);
            return Result.Success(EventMapper.ToDto(schoolEvent, new Dictionary<Guid, Pupil>()));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed class AssignEventPupilsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ISchoolEventRepository _events;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public AssignEventPupilsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ISchoolEventRepository events,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _events = events;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<SchoolEventDto>> HandleAsync(
        AssignEventPupilsCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.EventsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<SchoolEventDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageEvents(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.Forbidden, "Not permitted to assign pupils.");
        }

        var schoolEvent = await _events.GetByIdAsync(command.EventId, cancellationToken);
        if (schoolEvent is null)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.NotFound, "Event was not found.");
        }

        try
        {
            var pupilIds = (command.PupilIds ?? []).Distinct().ToList();
            var pupils = await _pupils.ListByIdsAsync(pupilIds, cancellationToken);
            if (pupils.Count != pupilIds.Count)
            {
                return Result.Failure<SchoolEventDto>(AppErrorCodes.ValidationFailed, "One or more pupils were not found.");
            }

            schoolEvent.AssignPupils(pupilIds);
            await _events.UpdateAsync(schoolEvent, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "events.assign",
                    "SchoolEvent",
                    $"Assigned {pupilIds.Count} pupils to {schoolEvent.Title}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    schoolEvent.Id),
                cancellationToken);
            return Result.Success(EventMapper.ToDto(schoolEvent, pupils.ToDictionary(p => p.Id)));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed class RecordEventConsentHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ISchoolEventRepository _events;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public RecordEventConsentHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ISchoolEventRepository events,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _events = events;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<SchoolEventDto>> HandleAsync(
        RecordEventConsentCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.EventsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<SchoolEventDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageEvents(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.Forbidden, "Not permitted to record consent.");
        }

        return await MutateAsync(
            command.EventId,
            e => e.RecordConsent(command.PupilId, command.ConsentStatus),
            "events.consent",
            "Recorded consent.",
            cancellationToken);
    }

    private async Task<Result<SchoolEventDto>> MutateAsync(
        Guid eventId,
        Action<SchoolEvent> mutate,
        string action,
        string summary,
        CancellationToken cancellationToken)
    {
        var schoolEvent = await _events.GetByIdAsync(eventId, cancellationToken);
        if (schoolEvent is null)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.NotFound, "Event was not found.");
        }

        try
        {
            mutate(schoolEvent);
            await _events.UpdateAsync(schoolEvent, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(action, "SchoolEvent", summary, _currentUser.UserId, _currentUser.Email, schoolEvent.Id),
                cancellationToken);
            var pupils = (await _pupils.ListByIdsAsync(
                schoolEvent.Assignments.Select(a => a.PupilId), cancellationToken)).ToDictionary(p => p.Id);
            return Result.Success(EventMapper.ToDto(schoolEvent, pupils));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed class RecordEventAttendanceHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ISchoolEventRepository _events;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public RecordEventAttendanceHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ISchoolEventRepository events,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _events = events;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<SchoolEventDto>> HandleAsync(
        RecordEventAttendanceCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.EventsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<SchoolEventDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageEvents(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.Forbidden, "Not permitted to record attendance.");
        }

        var schoolEvent = await _events.GetByIdAsync(command.EventId, cancellationToken);
        if (schoolEvent is null)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.NotFound, "Event was not found.");
        }

        try
        {
            schoolEvent.RecordAttendance(command.PupilId, command.AttendanceStatus);
            await _events.UpdateAsync(schoolEvent, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "events.attendance",
                    "SchoolEvent",
                    "Recorded event attendance.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    schoolEvent.Id),
                cancellationToken);
            var pupils = (await _pupils.ListByIdsAsync(
                schoolEvent.Assignments.Select(a => a.PupilId), cancellationToken)).ToDictionary(p => p.Id);
            return Result.Success(EventMapper.ToDto(schoolEvent, pupils));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed class CancelSchoolEventHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ISchoolEventRepository _events;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public CancelSchoolEventHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ISchoolEventRepository events,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _events = events;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<SchoolEventDto>> HandleAsync(
        CancelSchoolEventCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.EventsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<SchoolEventDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageEvents(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.Forbidden, "Not permitted to cancel events.");
        }

        var schoolEvent = await _events.GetByIdAsync(command.EventId, cancellationToken);
        if (schoolEvent is null)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.NotFound, "Event was not found.");
        }

        try
        {
            schoolEvent.Cancel();
            await _events.UpdateAsync(schoolEvent, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "events.cancel",
                    "SchoolEvent",
                    $"Cancelled {schoolEvent.Title}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    schoolEvent.Id),
                cancellationToken);
            var pupils = (await _pupils.ListByIdsAsync(
                schoolEvent.Assignments.Select(a => a.PupilId), cancellationToken)).ToDictionary(p => p.Id);
            return Result.Success(EventMapper.ToDto(schoolEvent, pupils));
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<SchoolEventDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

internal static class EventMapper
{
    public static SchoolEventDto ToDto(SchoolEvent schoolEvent, IReadOnlyDictionary<Guid, Pupil> pupils)
    {
        var assignments = schoolEvent.Assignments.Select(a =>
        {
            pupils.TryGetValue(a.PupilId, out var pupil);
            return new EventAssignmentDto(
                a.PupilId,
                pupil?.Name.GivenName ?? string.Empty,
                pupil?.Name.FamilyName ?? string.Empty,
                pupil?.YearGroup,
                a.ConsentStatus,
                a.AttendanceStatus);
        }).ToList();
        return new SchoolEventDto(
            schoolEvent.Id,
            schoolEvent.Title,
            schoolEvent.EventType,
            schoolEvent.StartsAt,
            schoolEvent.EndsAt,
            schoolEvent.Location,
            schoolEvent.Status,
            assignments.Count,
            assignments.Count(a => a.ConsentStatus == EventConsentStatuses.Granted),
            assignments.Count(a => a.AttendanceStatus == EventAttendanceStatuses.Present),
            assignments);
    }
}
