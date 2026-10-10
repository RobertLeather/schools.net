using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Analytics;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Application.Analytics;

public sealed record GetAnalyticsQuery(string? AcademicYear, string? Checkpoint);

public sealed class GetAnalyticsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly IProgressRecordRepository _records;
    private readonly IAnalyticsInterventionRepository _interventions;

    public GetAnalyticsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        IProgressRecordRepository records,
        IAnalyticsInterventionRepository interventions)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _records = records;
        _interventions = interventions;
    }

    public async Task<Result<AnalyticsSnapshotDto>> HandleAsync(
        GetAnalyticsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AnalyticsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<AnalyticsSnapshotDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewSecondary(_currentUser.Roles))
        {
            return Result.Failure<AnalyticsSnapshotDto>(AppErrorCodes.Forbidden, "Not permitted to view PASS Analytics.");
        }

        var (year, checkpoint) = ResolvePeriod(query.AcademicYear, query.Checkpoint);
        try
        {
            var pupils = await _pupils.ListAsync(cancellationToken);
            var records = await _records.ListAsync(year, checkpoint, pupilIds: null, cancellationToken);
            var interventions = await _interventions.ListAsync(year, status: null, cancellationToken);
            var snapshot = AnalyticsSnapshotBuilder.Build(pupils, records, interventions, year, checkpoint);
            return Result.Success(AnalyticsMapper.ToDto(snapshot));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<AnalyticsSnapshotDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }

    internal static (string Year, string Checkpoint) ResolvePeriod(string? academicYear, string? checkpoint)
    {
        var now = DateTimeOffset.UtcNow;
        var year = string.IsNullOrWhiteSpace(academicYear)
            ? ProgressCalendar.CurrentAcademicYear(now)
            : academicYear.Trim();
        var point = string.IsNullOrWhiteSpace(checkpoint)
            ? ProgressCalendar.CurrentCheckpoint(now)
            : checkpoint;
        return (year, point);
    }
}

public sealed record ListInterventionsQuery(string? AcademicYear, string? Status);

public sealed class ListInterventionsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly IAnalyticsInterventionRepository _interventions;

    public ListInterventionsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        IAnalyticsInterventionRepository interventions)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _interventions = interventions;
    }

    public async Task<Result<IReadOnlyList<InterventionDto>>> HandleAsync(
        ListInterventionsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AnalyticsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<InterventionDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewSecondary(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<InterventionDto>>(
                AppErrorCodes.Forbidden, "Not permitted to view interventions.");
        }

        var year = string.IsNullOrWhiteSpace(query.AcademicYear)
            ? ProgressCalendar.CurrentAcademicYear(DateTimeOffset.UtcNow)
            : query.AcademicYear.Trim();
        var interventions = await _interventions.ListAsync(year, query.Status, cancellationToken);
        var pupils = await _pupils.ListByIdsAsync(interventions.Select(i => i.PupilId).Distinct().ToList(), cancellationToken);
        var names = pupils.ToDictionary(p => p.Id);
        var dtos = interventions.Select(i =>
        {
            names.TryGetValue(i.PupilId, out var pupil);
            return AnalyticsMapper.ToDto(i, pupil?.Name.GivenName ?? string.Empty, pupil?.Name.FamilyName ?? string.Empty);
        }).ToList();
        return Result.Success<IReadOnlyList<InterventionDto>>(dtos);
    }
}

public sealed record OpenInterventionCommand(
    Guid PupilId,
    string Subject,
    string? AcademicYear,
    string Reason,
    string Action);

public sealed class OpenInterventionHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly IAnalyticsInterventionRepository _interventions;
    private readonly IAuditWriter _audit;

    public OpenInterventionHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        IAnalyticsInterventionRepository interventions,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _interventions = interventions;
        _audit = audit;
    }

    public async Task<Result<InterventionDto>> HandleAsync(
        OpenInterventionCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AnalyticsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<InterventionDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageAnalyticsEvidence(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<InterventionDto>(AppErrorCodes.Forbidden, "Not permitted to open an intervention.");
        }

        var pupil = await _pupils.GetByIdAsync(command.PupilId, cancellationToken);
        if (pupil is null)
        {
            return Result.Failure<InterventionDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        var keyStage = SecondaryFramework.KeyStageForYearGroup(pupil.YearGroup);
        if (keyStage is null)
        {
            return Result.Failure<InterventionDto>(
                AppErrorCodes.ValidationFailed, "Interventions cover KS3 to KS5 pupils only.");
        }

        var year = string.IsNullOrWhiteSpace(command.AcademicYear)
            ? ProgressCalendar.CurrentAcademicYear(DateTimeOffset.UtcNow)
            : command.AcademicYear.Trim();

        try
        {
            var subject = ProgressSubjects.Normalise(command.Subject);
            var existing = await _interventions.FindOpenAsync(command.PupilId, subject, year, cancellationToken);
            if (existing is not null)
            {
                return Result.Failure<InterventionDto>(
                    AppErrorCodes.Conflict, "An open intervention already exists for this pupil and subject.");
            }

            var intervention = AnalyticsIntervention.Open(
                command.PupilId,
                subject,
                year,
                keyStage,
                command.Reason,
                command.Action,
                _currentUser.UserId.Value);
            await _interventions.AddAsync(intervention, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "analytics.intervention.open",
                    "AnalyticsIntervention",
                    $"Opened {intervention.Subject} intervention for {pupil.Name.FamilyName}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    intervention.Id),
                cancellationToken);
            return Result.Success(AnalyticsMapper.ToDto(intervention, pupil.Name.GivenName, pupil.Name.FamilyName));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<InterventionDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record CloseInterventionCommand(Guid InterventionId);

public sealed class CloseInterventionHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly IAnalyticsInterventionRepository _interventions;
    private readonly IAuditWriter _audit;

    public CloseInterventionHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        IAnalyticsInterventionRepository interventions,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _interventions = interventions;
        _audit = audit;
    }

    public async Task<Result<InterventionDto>> HandleAsync(
        CloseInterventionCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AnalyticsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<InterventionDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageAnalyticsEvidence(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<InterventionDto>(AppErrorCodes.Forbidden, "Not permitted to close an intervention.");
        }

        var intervention = await _interventions.GetByIdAsync(command.InterventionId, cancellationToken);
        if (intervention is null)
        {
            return Result.Failure<InterventionDto>(AppErrorCodes.NotFound, "Intervention was not found.");
        }

        try
        {
            intervention.Close(_currentUser.UserId.Value);
            await _interventions.UpdateAsync(intervention, cancellationToken);
            var pupil = await _pupils.GetByIdAsync(intervention.PupilId, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "analytics.intervention.close",
                    "AnalyticsIntervention",
                    $"Closed {intervention.Subject} intervention.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    intervention.Id),
                cancellationToken);
            return Result.Success(AnalyticsMapper.ToDto(
                intervention,
                pupil?.Name.GivenName ?? string.Empty,
                pupil?.Name.FamilyName ?? string.Empty));
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<InterventionDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record ListSefEvidenceQuery(string? AcademicYear);

public sealed class ListSefEvidenceHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ISefEvidenceRepository _evidence;

    public ListSefEvidenceHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ISefEvidenceRepository evidence)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _evidence = evidence;
    }

    public async Task<Result<IReadOnlyList<SefEvidenceDto>>> HandleAsync(
        ListSefEvidenceQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AnalyticsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<SefEvidenceDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewSecondary(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<SefEvidenceDto>>(
                AppErrorCodes.Forbidden, "Not permitted to view SEF evidence.");
        }

        var year = string.IsNullOrWhiteSpace(query.AcademicYear)
            ? ProgressCalendar.CurrentAcademicYear(DateTimeOffset.UtcNow)
            : query.AcademicYear.Trim();
        var items = await _evidence.ListAsync(year, cancellationToken);
        return Result.Success<IReadOnlyList<SefEvidenceDto>>(items.Select(AnalyticsMapper.ToDto).ToList());
    }
}

public sealed record RecordSefEvidenceCommand(
    string? AcademicYear,
    string KeyStage,
    string Judgement,
    string Statement);

public sealed class RecordSefEvidenceHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ISefEvidenceRepository _evidence;
    private readonly IAuditWriter _audit;

    public RecordSefEvidenceHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ISefEvidenceRepository evidence,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _evidence = evidence;
        _audit = audit;
    }

    public async Task<Result<SefEvidenceDto>> HandleAsync(
        RecordSefEvidenceCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AnalyticsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<SefEvidenceDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageAnalyticsEvidence(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<SefEvidenceDto>(AppErrorCodes.Forbidden, "Not permitted to record SEF evidence.");
        }

        var year = string.IsNullOrWhiteSpace(command.AcademicYear)
            ? ProgressCalendar.CurrentAcademicYear(DateTimeOffset.UtcNow)
            : command.AcademicYear.Trim();

        try
        {
            var evidence = SefEvidence.Record(
                year,
                command.KeyStage,
                SefAspects.Progress,
                command.Judgement,
                command.Statement,
                _currentUser.UserId.Value);
            await _evidence.AddAsync(evidence, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "analytics.sef.record",
                    "SefEvidence",
                    $"Recorded {evidence.Judgement} SEF evidence for {evidence.KeyStage}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    evidence.Id),
                cancellationToken);
            return Result.Success(AnalyticsMapper.ToDto(evidence));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<SefEvidenceDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

internal static class AnalyticsMapper
{
    public static AnalyticsSnapshotDto ToDto(AnalyticsSnapshot snapshot) =>
        new(
            snapshot.AcademicYear,
            snapshot.Checkpoint,
            snapshot.KeyStages.Select(ks => new KeyStagePerformanceDto(
                ks.KeyStage,
                ks.PupilCount,
                ks.Subjects.Select(s => new SubjectPerformanceDto(
                    s.KeyStage,
                    s.Subject,
                    s.Assessed,
                    s.OnTrackOrAbove,
                    s.Below,
                    s.WellBelow,
                    s.ProgressRate)).ToList())).ToList(),
            snapshot.OnTrackOrAbove,
            snapshot.Assessed,
            snapshot.ProgressRate,
            snapshot.Candidates.Select(c => new InterventionCandidateDto(
                c.PupilId,
                c.GivenName,
                c.FamilyName,
                c.YearGroup,
                c.KeyStage,
                c.Subject,
                c.CurrentGrade,
                c.TargetGrade,
                c.Status)).ToList(),
            snapshot.SefLines.Select(l => new SefGeneratedLineDto(
                l.KeyStage,
                l.Subject,
                l.Judgement,
                l.OnTrackOrAbove,
                l.Assessed)).ToList());

    public static InterventionDto ToDto(AnalyticsIntervention intervention, string givenName, string familyName) =>
        new(
            intervention.Id,
            intervention.PupilId,
            givenName,
            familyName,
            intervention.Subject,
            intervention.AcademicYear,
            intervention.KeyStage,
            intervention.Reason,
            intervention.Action,
            intervention.Status,
            intervention.OpenedAt,
            intervention.ClosedAt);

    public static SefEvidenceDto ToDto(SefEvidence evidence) =>
        new(
            evidence.Id,
            evidence.AcademicYear,
            evidence.KeyStage,
            evidence.Aspect,
            evidence.Judgement,
            evidence.Statement,
            evidence.RecordedAt);
}
