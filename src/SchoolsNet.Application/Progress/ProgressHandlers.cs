using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Application.Progress;

public sealed record GetProgressBoardQuery(string? AcademicYear, string? Checkpoint, string? YearGroup, string? Subject);

public sealed class GetProgressBoardHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly IProgressRecordRepository _records;

    public GetProgressBoardHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        IProgressRecordRepository records)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _records = records;
    }

    public async Task<Result<ProgressBoardDto>> HandleAsync(
        GetProgressBoardQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ProgressAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<ProgressBoardDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewSecondary(_currentUser.Roles))
        {
            return Result.Failure<ProgressBoardDto>(AppErrorCodes.Forbidden, "Not permitted to view Pupil Progress.");
        }

        var now = DateTimeOffset.UtcNow;
        var year = string.IsNullOrWhiteSpace(query.AcademicYear)
            ? ProgressCalendar.CurrentAcademicYear(now)
            : query.AcademicYear.Trim();
        var checkpoint = string.IsNullOrWhiteSpace(query.Checkpoint)
            ? ProgressCalendar.CurrentCheckpoint(now)
            : query.Checkpoint;

        try
        {
            var pupils = await _pupils.ListAsync(cancellationToken);
            var records = await _records.ListAsync(year, checkpoint: null, pupilIds: null, cancellationToken);
            var board = ProgressBoardBuilder.Build(pupils, records, year, checkpoint, query.YearGroup, query.Subject);
            return Result.Success(ProgressMapper.ToDto(board));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<ProgressBoardDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record RecordProgressCommand(
    Guid PupilId,
    string Subject,
    string? AcademicYear,
    string? Checkpoint,
    string CurrentGrade,
    string TargetGrade,
    string Effort);

public sealed class RecordProgressHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly IProgressRecordRepository _records;
    private readonly IAuditWriter _audit;

    public RecordProgressHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        IProgressRecordRepository records,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _records = records;
        _audit = audit;
    }

    public async Task<Result<ProgressRecordDto>> HandleAsync(
        RecordProgressCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ProgressAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<ProgressRecordDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanRecordProgress(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<ProgressRecordDto>(AppErrorCodes.Forbidden, "Not permitted to record pupil progress.");
        }

        var pupil = await _pupils.GetByIdAsync(command.PupilId, cancellationToken);
        if (pupil is null)
        {
            return Result.Failure<ProgressRecordDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        var keyStage = SecondaryFramework.KeyStageForYearGroup(pupil.YearGroup);
        if (keyStage is null)
        {
            return Result.Failure<ProgressRecordDto>(
                AppErrorCodes.ValidationFailed, "Pupil Progress covers KS3 to KS5 year groups only.");
        }

        var now = DateTimeOffset.UtcNow;
        var year = string.IsNullOrWhiteSpace(command.AcademicYear)
            ? ProgressCalendar.CurrentAcademicYear(now)
            : command.AcademicYear.Trim();
        var checkpoint = string.IsNullOrWhiteSpace(command.Checkpoint)
            ? ProgressCalendar.CurrentCheckpoint(now)
            : command.Checkpoint;

        try
        {
            var existing = await _records.GetByKeyAsync(
                command.PupilId, command.Subject, year, checkpoint, cancellationToken);
            if (existing is null)
            {
                existing = ProgressRecord.Record(
                    command.PupilId,
                    command.Subject,
                    year,
                    checkpoint,
                    keyStage,
                    pupil.YearGroup ?? keyStage,
                    command.CurrentGrade,
                    command.TargetGrade,
                    command.Effort,
                    _currentUser.UserId.Value);
                await _records.AddAsync(existing, cancellationToken);
            }
            else
            {
                existing.UpdateGrades(
                    command.CurrentGrade,
                    command.TargetGrade,
                    command.Effort,
                    _currentUser.UserId.Value);
                await _records.UpdateAsync(existing, cancellationToken);
            }

            await _audit.WriteAsync(
                AuditEvent.Create(
                    "progress.record",
                    "ProgressRecord",
                    $"Recorded {existing.Subject} {existing.CurrentGrade}/{existing.TargetGrade} for {pupil.Name.FamilyName}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    existing.Id),
                cancellationToken);

            return Result.Success(ProgressMapper.ToDto(existing));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<ProgressRecordDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

internal static class ProgressMapper
{
    public static ProgressBoardDto ToDto(ProgressBoard board) =>
        new(
            board.AcademicYear,
            board.Checkpoint,
            board.YearGroup,
            board.Subject,
            board.Subjects,
            board.Rows.Select(r => new ProgressPupilRowDto(
                r.PupilId,
                r.GivenName,
                r.FamilyName,
                r.YearGroup,
                r.KeyStage,
                r.Cells.Select(c => new ProgressCellDto(
                    c.PupilId,
                    c.Subject,
                    c.CurrentGrade,
                    c.TargetGrade,
                    c.Effort,
                    c.Status,
                    c.NeedsIntervention,
                    c.RecordId)).ToList(),
                r.NeedsIntervention)).ToList(),
            board.InterventionPupilCount);

    public static ProgressRecordDto ToDto(ProgressRecord record) =>
        new(
            record.Id,
            record.PupilId,
            record.Subject,
            record.AcademicYear,
            record.Checkpoint,
            record.KeyStage,
            record.YearGroup,
            record.CurrentGrade,
            record.TargetGrade,
            record.Effort,
            record.Status,
            record.NeedsIntervention);
}
