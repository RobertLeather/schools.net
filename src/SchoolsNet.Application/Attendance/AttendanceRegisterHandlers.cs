using System.Text.Json;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Attendance;

public sealed record ListAttendanceCodesQuery;

public sealed class ListAttendanceCodesHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAttendanceCodeRepository _codes;

    public ListAttendanceCodesHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAttendanceCodeRepository codes)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _codes = codes;
    }

    public async Task<Result<IReadOnlyList<AttendanceCodeDto>>> HandleAsync(
        ListAttendanceCodesQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<AttendanceCodeDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var codes = await _codes.ListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<AttendanceCodeDto>>(
            codes.Select(c => new AttendanceCodeDto(c.Code, c.Description, c.StatisticalMeaning)).ToList());
    }
}

public sealed record ListRegistersQuery(DateOnly? From, DateOnly? To, Guid? TeachingGroupId);

public sealed class ListRegistersHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAttendanceRegisterRepository _registers;
    private readonly ITeachingGroupRepository _groups;

    public ListRegistersHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAttendanceRegisterRepository registers,
        ITeachingGroupRepository groups)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _groups = groups;
    }

    public async Task<Result<IReadOnlyList<AttendanceRegisterSummaryDto>>> HandleAsync(
        ListRegistersQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<AttendanceRegisterSummaryDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var registers = await _registers.ListAsync(query.From, query.To, query.TeachingGroupId, cancellationToken);
        var groups = (await _groups.ListAsync(cancellationToken)).ToDictionary(g => g.Id);
        var dtos = registers.Select(r => new AttendanceRegisterSummaryDto(
            r.Id,
            r.TeachingGroupId,
            groups.TryGetValue(r.TeachingGroupId, out var group) ? group.Name : r.TeachingGroupId.ToString(),
            r.SessionDate,
            r.Session,
            r.Status,
            r.Marks.Count)).ToList();

        return Result.Success<IReadOnlyList<AttendanceRegisterSummaryDto>>(dtos);
    }
}

public sealed record OpenRegisterCommand(Guid TeachingGroupId, DateOnly SessionDate, string Session);

public sealed class OpenRegisterHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAttendanceRegisterRepository _registers;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public OpenRegisterHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAttendanceRegisterRepository registers,
        ITeachingGroupRepository groups,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _groups = groups;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<AttendanceRegisterDto>> HandleAsync(
        OpenRegisterCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<AttendanceRegisterDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTakeRegister(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.Forbidden, "Not permitted to take registers.");
        }

        var group = await _groups.GetByIdAsync(command.TeachingGroupId, cancellationToken);
        if (group is null)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.NotFound, "Teaching group was not found.");
        }

        var existing = await _registers.GetByGroupSessionAsync(
            command.TeachingGroupId,
            command.SessionDate,
            command.Session,
            cancellationToken);
        if (existing is not null)
        {
            return Result.Success(await RegisterMapper.MapAsync(existing, group.Name, _pupils, cancellationToken));
        }

        AttendanceRegister register;
        try
        {
            register = AttendanceRegister.Open(
                command.TeachingGroupId,
                command.SessionDate,
                command.Session,
                _currentUser.UserId.Value);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _registers.AddAsync(register, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "attendance.register_opened",
                "AttendanceRegister",
                $"Register opened for {group.Name} {register.SessionDate:yyyy-MM-dd} {register.Session}.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: register.Id),
            cancellationToken);

        return Result.Success(await RegisterMapper.MapAsync(register, group.Name, _pupils, cancellationToken));
    }
}

public sealed record GetRegisterQuery(Guid RegisterId);

public sealed class GetRegisterHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAttendanceRegisterRepository _registers;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;

    public GetRegisterHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAttendanceRegisterRepository registers,
        ITeachingGroupRepository groups,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _groups = groups;
        _pupils = pupils;
    }

    public async Task<Result<AttendanceRegisterDto>> HandleAsync(
        GetRegisterQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<AttendanceRegisterDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var register = await _registers.GetByIdAsync(query.RegisterId, cancellationToken);
        if (register is null)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.NotFound, "Register was not found.");
        }

        var group = await _groups.GetByIdAsync(register.TeachingGroupId, cancellationToken);
        return Result.Success(await RegisterMapper.MapAsync(
            register,
            group?.Name ?? register.TeachingGroupId.ToString(),
            _pupils,
            cancellationToken));
    }
}

public sealed record SaveRegisterMark(Guid PupilId, string Code, string? Notes);

public sealed record SaveRegisterCommand(Guid RegisterId, IReadOnlyList<SaveRegisterMark> Marks);

public sealed class SaveRegisterHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAttendanceRegisterRepository _registers;
    private readonly IAttendanceCodeRepository _codes;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public SaveRegisterHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAttendanceRegisterRepository registers,
        IAttendanceCodeRepository codes,
        ITeachingGroupRepository groups,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _codes = codes;
        _groups = groups;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<AttendanceRegisterDto>> HandleAsync(
        SaveRegisterCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<AttendanceRegisterDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTakeRegister(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.Forbidden, "Not permitted to take registers.");
        }

        var register = await _registers.GetByIdAsync(command.RegisterId, cancellationToken);
        if (register is null)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.NotFound, "Register was not found.");
        }

        var validCodes = (await _codes.ListAsync(cancellationToken))
            .Select(c => c.Code)
            .ToHashSet(StringComparer.Ordinal);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        try
        {
            register.SaveMarks(
                (command.Marks ?? []).Select(m => new AttendanceMarkInput(m.PupilId, m.Code, m.Notes)),
                validCodes,
                _currentUser.UserId.Value,
                today);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.Forbidden, ex.Message);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _registers.UpdateAsync(register, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "attendance.register_saved",
                "AttendanceRegister",
                $"Register saved with {register.Marks.Count} marks.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: register.Id),
            cancellationToken);

        var group = await _groups.GetByIdAsync(register.TeachingGroupId, cancellationToken);
        return Result.Success(await RegisterMapper.MapAsync(
            register,
            group?.Name ?? register.TeachingGroupId.ToString(),
            _pupils,
            cancellationToken));
    }
}

public sealed record ReopenRegisterCommand(Guid RegisterId);

public sealed class ReopenRegisterHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAttendanceRegisterRepository _registers;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public ReopenRegisterHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAttendanceRegisterRepository registers,
        ITeachingGroupRepository groups,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _groups = groups;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<AttendanceRegisterDto>> HandleAsync(
        ReopenRegisterCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<AttendanceRegisterDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTakeRegister(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.Forbidden, "Not permitted to take registers.");
        }

        var register = await _registers.GetByIdAsync(command.RegisterId, cancellationToken);
        if (register is null)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.NotFound, "Register was not found.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        try
        {
            register.Reopen(today);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.Forbidden, ex.Message);
        }

        await _registers.UpdateAsync(register, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "attendance.register_reopened",
                "AttendanceRegister",
                "Register reopened for same-day edits.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: register.Id),
            cancellationToken);

        var group = await _groups.GetByIdAsync(register.TeachingGroupId, cancellationToken);
        return Result.Success(await RegisterMapper.MapAsync(
            register,
            group?.Name ?? register.TeachingGroupId.ToString(),
            _pupils,
            cancellationToken));
    }
}

public sealed record AmendAttendanceMarkCommand(Guid RegisterId, Guid PupilId, string Code, string? Notes);

public sealed class AmendAttendanceMarkHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAttendanceRegisterRepository _registers;
    private readonly IAttendanceCodeRepository _codes;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public AmendAttendanceMarkHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAttendanceRegisterRepository registers,
        IAttendanceCodeRepository codes,
        ITeachingGroupRepository groups,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _codes = codes;
        _groups = groups;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<AttendanceRegisterDto>> HandleAsync(
        AmendAttendanceMarkCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<AttendanceRegisterDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (_currentUser.UserId is null)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var register = await _registers.GetByIdAsync(command.RegisterId, cancellationToken);
        if (register is null)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.NotFound, "Register was not found.");
        }

        var authorised = AccessPolicies.CanAmendHistoricalAttendance(_currentUser.Roles);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (register.SessionDate < today && !authorised)
        {
            return Result.Failure<AttendanceRegisterDto>(
                AppErrorCodes.Forbidden,
                "Historical registers can only be amended by authorised staff.");
        }

        if (register.SessionDate >= today && !AccessPolicies.CanTakeRegister(_currentUser.Roles))
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.Forbidden, "Not permitted to take registers.");
        }

        var validCodes = (await _codes.ListAsync(cancellationToken))
            .Select(c => c.Code)
            .ToHashSet(StringComparer.Ordinal);
        var previous = register.Marks.FirstOrDefault(m => m.PupilId == command.PupilId)?.Code;

        try
        {
            register.AmendMark(
                command.PupilId,
                command.Code,
                command.Notes,
                _currentUser.UserId.Value,
                authorised,
                today,
                validCodes);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.Forbidden, ex.Message);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<AttendanceRegisterDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _registers.UpdateAsync(register, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "attendance.mark_amended",
                "AttendanceRegister",
                $"Attendance mark amended for pupil {command.PupilId}.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: register.Id,
                metadataJson: JsonSerializer.Serialize(new
                {
                    pupilId = command.PupilId,
                    previousCode = previous,
                    newCode = command.Code
                })),
            cancellationToken);

        var group = await _groups.GetByIdAsync(register.TeachingGroupId, cancellationToken);
        return Result.Success(await RegisterMapper.MapAsync(
            register,
            group?.Name ?? register.TeachingGroupId.ToString(),
            _pupils,
            cancellationToken));
    }
}

internal static class RegisterMapper
{
    public static async Task<AttendanceRegisterDto> MapAsync(
        AttendanceRegister register,
        string groupName,
        IPupilRepository pupils,
        CancellationToken cancellationToken)
    {
        var pupilIds = register.Marks.Select(m => m.PupilId).Distinct().ToList();
        var pupilList = await pupils.ListByIdsAsync(pupilIds, cancellationToken);
        var byId = pupilList.ToDictionary(p => p.Id);

        var marks = register.Marks
            .Select(m =>
            {
                byId.TryGetValue(m.PupilId, out var pupil);
                return new AttendanceMarkDto(
                    m.PupilId,
                    pupil?.Name.GivenName ?? string.Empty,
                    pupil?.Name.FamilyName ?? string.Empty,
                    m.Code,
                    m.Notes,
                    m.MarkedAt,
                    m.LastAmendedAt);
            })
            .OrderBy(m => m.FamilyName)
            .ThenBy(m => m.GivenName)
            .ToList();

        return new AttendanceRegisterDto(
            register.Id,
            register.TeachingGroupId,
            groupName,
            register.SessionDate,
            register.Session,
            register.Status,
            register.TakenByUserId,
            register.TakenAt,
            marks);
    }
}
