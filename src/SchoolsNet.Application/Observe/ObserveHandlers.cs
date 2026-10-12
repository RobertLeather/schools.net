using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Observe;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Observe;

public sealed record ListImprovementPrioritiesQuery(string? AcademicYear);

public sealed class ListImprovementPrioritiesHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IImprovementPriorityRepository _priorities;

    public ListImprovementPrioritiesHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IImprovementPriorityRepository priorities)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _priorities = priorities;
    }

    public async Task<Result<IReadOnlyList<ImprovementPriorityDto>>> HandleAsync(
        ListImprovementPrioritiesQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ObserveAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<ImprovementPriorityDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewObserve(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<ImprovementPriorityDto>>(
                AppErrorCodes.Forbidden, "Not permitted to view PASS Observe.");
        }

        try
        {
            var year = string.IsNullOrWhiteSpace(query.AcademicYear)
                ? null
                : ImprovementPriority.NormaliseAcademicYear(query.AcademicYear);
            var priorities = await _priorities.ListAsync(year, cancellationToken);
            return Result.Success<IReadOnlyList<ImprovementPriorityDto>>(
                priorities.Select(ObserveMapper.ToDto).ToList());
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<IReadOnlyList<ImprovementPriorityDto>>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed class OpenImprovementPriorityHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IImprovementPriorityRepository _priorities;
    private readonly IAuditWriter _audit;

    public OpenImprovementPriorityHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IImprovementPriorityRepository priorities,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _priorities = priorities;
        _audit = audit;
    }

    public async Task<Result<ImprovementPriorityDto>> HandleAsync(
        OpenImprovementPriorityCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ObserveAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<ImprovementPriorityDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanRecordObserve(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<ImprovementPriorityDto>(
                AppErrorCodes.Forbidden, "Not permitted to open improvement priorities.");
        }

        try
        {
            var priority = ImprovementPriority.Open(
                command.Title, command.Description, command.AcademicYear, _currentUser.UserId.Value);
            await _priorities.AddAsync(priority, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "observe.priority",
                    "ImprovementPriority",
                    $"Opened priority {priority.Title}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    priority.Id),
                cancellationToken);
            return Result.Success(ObserveMapper.ToDto(priority));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<ImprovementPriorityDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record ListLessonObservationsQuery(Guid? ImprovementPriorityId);

public sealed class ListLessonObservationsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ILessonObservationRepository _observations;
    private readonly IImprovementPriorityRepository _priorities;
    private readonly IStaffRepository _staff;

    public ListLessonObservationsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ILessonObservationRepository observations,
        IImprovementPriorityRepository priorities,
        IStaffRepository staff)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _observations = observations;
        _priorities = priorities;
        _staff = staff;
    }

    public async Task<Result<IReadOnlyList<LessonObservationDto>>> HandleAsync(
        ListLessonObservationsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ObserveAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<LessonObservationDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewObserve(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<LessonObservationDto>>(
                AppErrorCodes.Forbidden, "Not permitted to view PASS Observe.");
        }

        var observations = await _observations.ListAsync(query.ImprovementPriorityId, cancellationToken);
        var staff = (await _staff.ListAsync(cancellationToken)).ToDictionary(s => s.Id);
        var priorities = (await _priorities.ListAsync(null, cancellationToken)).ToDictionary(p => p.Id);
        return Result.Success<IReadOnlyList<LessonObservationDto>>(
            observations.Select(o => ObserveMapper.ToDto(o, staff, priorities)).ToList());
    }
}

public sealed class RecordLessonObservationHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ILessonObservationRepository _observations;
    private readonly IImprovementPriorityRepository _priorities;
    private readonly IStaffRepository _staff;
    private readonly IAuditWriter _audit;

    public RecordLessonObservationHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ILessonObservationRepository observations,
        IImprovementPriorityRepository priorities,
        IStaffRepository staff,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _observations = observations;
        _priorities = priorities;
        _staff = staff;
        _audit = audit;
    }

    public async Task<Result<LessonObservationDto>> HandleAsync(
        RecordLessonObservationCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ObserveAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<LessonObservationDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanRecordObserve(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<LessonObservationDto>(
                AppErrorCodes.Forbidden, "Not permitted to record lesson observations.");
        }

        var teacher = await _staff.GetByIdAsync(command.TeacherStaffId, cancellationToken);
        if (teacher is null)
        {
            return Result.Failure<LessonObservationDto>(AppErrorCodes.NotFound, "Teacher was not found.");
        }

        var priority = await _priorities.GetByIdAsync(command.ImprovementPriorityId, cancellationToken);
        if (priority is null)
        {
            return Result.Failure<LessonObservationDto>(AppErrorCodes.NotFound, "Improvement priority was not found.");
        }

        if (priority.Status != ImprovementPriorityStatuses.Open)
        {
            return Result.Failure<LessonObservationDto>(
                AppErrorCodes.ValidationFailed, "Observations must link to an open improvement priority.");
        }

        try
        {
            var observation = LessonObservation.Record(
                command.TeacherStaffId,
                _currentUser.UserId.Value,
                command.ImprovementPriorityId,
                command.ObservedAt,
                command.Subject,
                command.YearGroup,
                command.Judgement,
                command.Notes);
            await _observations.AddAsync(observation, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "observe.record",
                    "LessonObservation",
                    $"Recorded observation of {teacher.Name.FamilyName} against {priority.Title}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    observation.Id),
                cancellationToken);
            return Result.Success(ObserveMapper.ToDto(
                observation,
                new Dictionary<Guid, StaffMember> { [teacher.Id] = teacher },
                new Dictionary<Guid, ImprovementPriority> { [priority.Id] = priority }));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<LessonObservationDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

internal static class ObserveMapper
{
    public static ImprovementPriorityDto ToDto(ImprovementPriority priority) =>
        new(priority.Id, priority.Title, priority.Description, priority.AcademicYear, priority.Status, priority.CreatedAt);

    public static LessonObservationDto ToDto(
        LessonObservation observation,
        IReadOnlyDictionary<Guid, StaffMember> staff,
        IReadOnlyDictionary<Guid, ImprovementPriority> priorities)
    {
        staff.TryGetValue(observation.TeacherStaffId, out var teacher);
        priorities.TryGetValue(observation.ImprovementPriorityId, out var priority);
        return new LessonObservationDto(
            observation.Id,
            observation.TeacherStaffId,
            teacher?.Name.GivenName ?? string.Empty,
            teacher?.Name.FamilyName ?? string.Empty,
            observation.ImprovementPriorityId,
            priority?.Title ?? string.Empty,
            observation.ObservedAt,
            observation.Subject,
            observation.YearGroup,
            observation.Judgement,
            observation.Notes);
    }
}
