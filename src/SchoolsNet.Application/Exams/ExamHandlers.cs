using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Exams;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Application.Exams;

public sealed record ListExamEntriesQuery(string? Series);

public sealed class ListExamEntriesHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly IExamEntryRepository _entries;

    public ListExamEntriesHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        IExamEntryRepository entries)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _entries = entries;
    }

    public async Task<Result<IReadOnlyList<ExamEntryDto>>> HandleAsync(
        ListExamEntriesQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ExamsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<ExamEntryDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewExams(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<ExamEntryDto>>(AppErrorCodes.Forbidden, "Not permitted to view exam entries.");
        }

        try
        {
            var series = string.IsNullOrWhiteSpace(query.Series) ? null : ExamSeries.Normalise(query.Series);
            var entries = await _entries.ListAsync(series, cancellationToken);
            var pupils = await _pupils.ListByIdsAsync(entries.Select(e => e.PupilId).Distinct().ToList(), cancellationToken);
            var names = pupils.ToDictionary(p => p.Id);
            var dtos = entries.Select(entry =>
            {
                names.TryGetValue(entry.PupilId, out var pupil);
                return ExamMapper.ToDto(entry, pupil?.Name.GivenName ?? string.Empty, pupil?.Name.FamilyName ?? string.Empty, pupil?.YearGroup);
            }).ToList();
            return Result.Success<IReadOnlyList<ExamEntryDto>>(dtos);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<IReadOnlyList<ExamEntryDto>>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record EnterExamCommand(
    Guid PupilId,
    string Qualification,
    string Subject,
    string Series,
    string EntryCode);

public sealed class EnterExamHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly IExamEntryRepository _entries;
    private readonly IAuditWriter _audit;

    public EnterExamHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        IExamEntryRepository entries,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _entries = entries;
        _audit = audit;
    }

    public async Task<Result<ExamEntryDto>> HandleAsync(
        EnterExamCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ExamsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<ExamEntryDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageExams(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<ExamEntryDto>(AppErrorCodes.Forbidden, "Not permitted to enter exams.");
        }

        var pupil = await _pupils.GetByIdAsync(command.PupilId, cancellationToken);
        if (pupil is null)
        {
            return Result.Failure<ExamEntryDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        var keyStage = SecondaryFramework.KeyStageForYearGroup(pupil.YearGroup);
        if (keyStage is null)
        {
            return Result.Failure<ExamEntryDto>(
                AppErrorCodes.ValidationFailed, "Exam entries cover KS4 and KS5 pupils only.");
        }

        try
        {
            var qualification = ExamQualifications.Normalise(command.Qualification);
            var subject = ProgressSubjects.Normalise(command.Subject);
            var series = ExamSeries.Normalise(command.Series);
            var existing = await _entries.GetByKeyAsync(command.PupilId, qualification, subject, series, cancellationToken);
            if (existing is not null)
            {
                return Result.Failure<ExamEntryDto>(
                    AppErrorCodes.Conflict, "This pupil is already entered for the subject in that series.");
            }

            var entry = ExamEntry.Enter(
                command.PupilId,
                qualification,
                subject,
                series,
                command.EntryCode,
                keyStage,
                _currentUser.UserId.Value);
            await _entries.AddAsync(entry, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "exams.enter",
                    "ExamEntry",
                    $"Entered {pupil.Name.FamilyName} for {entry.Qualification} {entry.Subject} {entry.Series}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    entry.Id),
                cancellationToken);
            return Result.Success(ExamMapper.ToDto(entry, pupil.Name.GivenName, pupil.Name.FamilyName, pupil.YearGroup));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<ExamEntryDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record RecordExamResultCommand(Guid EntryId, string Grade);

public sealed class RecordExamResultHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly IExamEntryRepository _entries;
    private readonly IAuditWriter _audit;

    public RecordExamResultHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        IExamEntryRepository entries,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _entries = entries;
        _audit = audit;
    }

    public async Task<Result<ExamEntryDto>> HandleAsync(
        RecordExamResultCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ExamsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<ExamEntryDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageExams(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<ExamEntryDto>(AppErrorCodes.Forbidden, "Not permitted to record exam results.");
        }

        var entry = await _entries.GetByIdAsync(command.EntryId, cancellationToken);
        if (entry is null)
        {
            return Result.Failure<ExamEntryDto>(AppErrorCodes.NotFound, "Exam entry was not found.");
        }

        try
        {
            entry.RecordResult(command.Grade, _currentUser.UserId.Value);
            await _entries.UpdateAsync(entry, cancellationToken);
            var pupil = await _pupils.GetByIdAsync(entry.PupilId, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "exams.result",
                    "ExamEntry",
                    $"Recorded result {entry.ResultGrade} for {entry.Subject}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    entry.Id),
                cancellationToken);
            return Result.Success(ExamMapper.ToDto(
                entry,
                pupil?.Name.GivenName ?? string.Empty,
                pupil?.Name.FamilyName ?? string.Empty,
                pupil?.YearGroup));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<ExamEntryDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<ExamEntryDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record WithdrawExamCommand(Guid EntryId);

public sealed class WithdrawExamHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly IExamEntryRepository _entries;
    private readonly IAuditWriter _audit;

    public WithdrawExamHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        IExamEntryRepository entries,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _entries = entries;
        _audit = audit;
    }

    public async Task<Result<ExamEntryDto>> HandleAsync(
        WithdrawExamCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ExamsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<ExamEntryDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageExams(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<ExamEntryDto>(AppErrorCodes.Forbidden, "Not permitted to withdraw exam entries.");
        }

        var entry = await _entries.GetByIdAsync(command.EntryId, cancellationToken);
        if (entry is null)
        {
            return Result.Failure<ExamEntryDto>(AppErrorCodes.NotFound, "Exam entry was not found.");
        }

        try
        {
            entry.Withdraw(_currentUser.UserId.Value);
            await _entries.UpdateAsync(entry, cancellationToken);
            var pupil = await _pupils.GetByIdAsync(entry.PupilId, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "exams.withdraw",
                    "ExamEntry",
                    $"Withdrew {entry.Subject} entry.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    entry.Id),
                cancellationToken);
            return Result.Success(ExamMapper.ToDto(
                entry,
                pupil?.Name.GivenName ?? string.Empty,
                pupil?.Name.FamilyName ?? string.Empty,
                pupil?.YearGroup));
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<ExamEntryDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

internal static class ExamMapper
{
    public static ExamEntryDto ToDto(ExamEntry entry, string givenName, string familyName, string? yearGroup) =>
        new(
            entry.Id,
            entry.PupilId,
            givenName,
            familyName,
            yearGroup is null ? null : SecondaryFramework.DisplayYearGroup(yearGroup),
            entry.Qualification,
            entry.Subject,
            entry.Series,
            entry.EntryCode,
            entry.KeyStage,
            entry.Status,
            entry.ResultGrade);
}
