using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tracker;

namespace SchoolsNet.Application.Tracker;

public sealed record ListTrackerClassesQuery;

public sealed class ListTrackerClassesHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ITeachingGroupRepository _groups;

    public ListTrackerClassesHandler(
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

    public async Task<Result<IReadOnlyList<TrackerClassSummaryDto>>> HandleAsync(
        ListTrackerClassesQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TrackerAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<TrackerClassSummaryDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewTracker(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<TrackerClassSummaryDto>>(
                AppErrorCodes.Forbidden, "Not permitted to view PASS Tracker.");
        }

        var groups = await _groups.ListAsync(cancellationToken);
        var dtos = new List<TrackerClassSummaryDto>();
        foreach (var group in groups.Where(g => TrackerFramework.IsPrimaryYearGroup(g.YearGroup) || g.YearGroup is null))
        {
            var members = await _groups.ListMembershipsAsync(group.Id, cancellationToken);
            dtos.Add(new TrackerClassSummaryDto(group.Id, group.Name, group.Code, group.YearGroup, members.Count));
        }

        return Result.Success<IReadOnlyList<TrackerClassSummaryDto>>(dtos);
    }
}

public sealed record GetTrackerClassQuery(Guid? TeachingGroupId, string? AcademicYear, string? Term);

public sealed class GetTrackerClassHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;
    private readonly ITrackerJudgementRepository _judgements;
    private readonly IStatutoryAssessmentRepository _statutory;

    public GetTrackerClassHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ITeachingGroupRepository groups,
        IPupilRepository pupils,
        ITrackerJudgementRepository judgements,
        IStatutoryAssessmentRepository statutory)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _groups = groups;
        _pupils = pupils;
        _judgements = judgements;
        _statutory = statutory;
    }

    public async Task<Result<TrackerGridDto>> HandleAsync(
        GetTrackerClassQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TrackerAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<TrackerGridDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewTracker(_currentUser.Roles))
        {
            return Result.Failure<TrackerGridDto>(AppErrorCodes.Forbidden, "Not permitted to view PASS Tracker.");
        }

        var now = DateTimeOffset.UtcNow;
        var year = string.IsNullOrWhiteSpace(query.AcademicYear)
            ? TrackerCalendar.CurrentAcademicYear(now)
            : query.AcademicYear.Trim();
        var term = string.IsNullOrWhiteSpace(query.Term)
            ? TrackerCalendar.CurrentTerm(now)
            : TrackerTerms.Normalise(query.Term);

        Domain.Organisation.TeachingGroup? group = null;
        IReadOnlyList<Domain.People.Pupil> pupils;
        if (query.TeachingGroupId is { } groupId)
        {
            group = await _groups.GetByIdAsync(groupId, cancellationToken);
            if (group is null)
            {
                return Result.Failure<TrackerGridDto>(AppErrorCodes.NotFound, "Teaching group was not found.");
            }

            var memberIds = (await _groups.ListMembershipsAsync(group.Id, cancellationToken))
                .Select(m => m.PupilId)
                .ToList();
            pupils = await _pupils.ListByIdsAsync(memberIds, cancellationToken);
        }
        else
        {
            pupils = await _pupils.ListAsync(cancellationToken);
        }

        var pupilIds = pupils.Select(p => p.Id).ToList();
        var judgements = await _judgements.ListAsync(year, term: null, pupilIds, cancellationToken);
        var statutory = await _statutory.ListAsync(null, null, year, cancellationToken);
        var grid = TrackerGridBuilder.Build(group, pupils, judgements, statutory, year, term);
        return Result.Success(TrackerMapper.ToDto(grid));
    }
}

public sealed record GetTrackerGapsQuery(Guid? TeachingGroupId, string? AcademicYear, string? Term);

public sealed class GetTrackerGapsHandler
{
    private readonly GetTrackerClassHandler _grid;

    public GetTrackerGapsHandler(GetTrackerClassHandler grid) => _grid = grid;

    public async Task<Result<IReadOnlyList<TrackerGapDto>>> HandleAsync(
        GetTrackerGapsQuery query,
        CancellationToken cancellationToken = default)
    {
        var grid = await _grid.HandleAsync(
            new GetTrackerClassQuery(query.TeachingGroupId, query.AcademicYear, query.Term),
            cancellationToken);
        if (!grid.Succeeded)
        {
            return Result.Failure<IReadOnlyList<TrackerGapDto>>(grid.ErrorCode!, grid.ErrorMessage!);
        }

        var gaps = grid.Value!.Rows
            .Where(r => r.HasGap)
            .Select(r => new TrackerGapDto(
                r.PupilId,
                r.GivenName,
                r.FamilyName,
                r.YearGroup,
                r.KeyStage,
                r.Cells.Where(c => c.IsGap).Select(c => c.Subject).ToList()))
            .ToList();
        return Result.Success<IReadOnlyList<TrackerGapDto>>(gaps);
    }
}

public sealed record RecordFormativeJudgementCommand(
    Guid PupilId,
    string Subject,
    string? AcademicYear,
    string? Term,
    string Outcome);

public sealed class RecordFormativeJudgementHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly ITrackerJudgementRepository _judgements;
    private readonly IAuditWriter _audit;

    public RecordFormativeJudgementHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        ITrackerJudgementRepository judgements,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _judgements = judgements;
        _audit = audit;
    }

    public async Task<Result<TrackerJudgementDto>> HandleAsync(
        RecordFormativeJudgementCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TrackerAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<TrackerJudgementDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanUpdateFormativeJudgements(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<TrackerJudgementDto>(
                AppErrorCodes.Forbidden, "Not permitted to update formative tracker judgements.");
        }

        var pupil = await _pupils.GetByIdAsync(command.PupilId, cancellationToken);
        if (pupil is null)
        {
            return Result.Failure<TrackerJudgementDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        if (!TrackerFramework.IsPrimaryYearGroup(pupil.YearGroup))
        {
            return Result.Failure<TrackerJudgementDto>(
                AppErrorCodes.ValidationFailed, "PASS Tracker covers EYFS to KS2 year groups only.");
        }

        var now = DateTimeOffset.UtcNow;
        var year = string.IsNullOrWhiteSpace(command.AcademicYear)
            ? TrackerCalendar.CurrentAcademicYear(now)
            : command.AcademicYear.Trim();
        var term = string.IsNullOrWhiteSpace(command.Term)
            ? TrackerCalendar.CurrentTerm(now)
            : command.Term;

        try
        {
            var existing = await _judgements.GetByKeyAsync(
                command.PupilId, command.Subject, year, term, cancellationToken);
            if (existing is null)
            {
                existing = TrackerJudgement.Record(
                    command.PupilId,
                    command.Subject,
                    year,
                    term,
                    command.Outcome,
                    TrackerSources.Formative,
                    _currentUser.UserId.Value);
                await _judgements.AddAsync(existing, cancellationToken);
            }
            else
            {
                existing.UpdateOutcome(command.Outcome, TrackerSources.Formative, _currentUser.UserId.Value);
                await _judgements.UpdateAsync(existing, cancellationToken);
            }

            await _audit.WriteAsync(
                AuditEvent.Create(
                    "tracker.formative",
                    "TrackerJudgement",
                    $"Recorded {existing.Subject} {existing.Outcome} for {pupil.Name.FamilyName}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    existing.Id),
                cancellationToken);

            return Result.Success(TrackerMapper.ToDto(existing));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<TrackerJudgementDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<TrackerJudgementDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record IngestMisAssessmentsCommand(string? AcademicYear);

public sealed class IngestMisAssessmentsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IStatutoryAssessmentRepository _statutory;
    private readonly ITrackerJudgementRepository _judgements;
    private readonly IAuditWriter _audit;

    public IngestMisAssessmentsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IStatutoryAssessmentRepository statutory,
        ITrackerJudgementRepository judgements,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _statutory = statutory;
        _judgements = judgements;
        _audit = audit;
    }

    public async Task<Result<TrackerIngestResultDto>> HandleAsync(
        IngestMisAssessmentsCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TrackerAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<TrackerIngestResultDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewTracker(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<TrackerIngestResultDto>(
                AppErrorCodes.Forbidden, "Not permitted to ingest MIS assessments into PASS Tracker.");
        }

        var year = string.IsNullOrWhiteSpace(command.AcademicYear)
            ? TrackerCalendar.CurrentAcademicYear(DateTimeOffset.UtcNow)
            : command.AcademicYear.Trim();
        var results = await _statutory.ListAsync(null, null, year, cancellationToken);
        var existing = await _judgements.ListAsync(year, term: null, pupilIds: null, cancellationToken);
        var plan = TrackerIngestor.Plan(results, existing, _currentUser.UserId.Value);

        foreach (var created in TrackerIngestor.ApplyInserts(plan))
        {
            await _judgements.AddAsync(created, cancellationToken);
        }

        foreach (var (judgement, mapping) in plan.Updates)
        {
            judgement.UpdateOutcome(
                mapping.Outcome,
                TrackerSources.Statutory,
                _currentUser.UserId.Value,
                mapping.StatutoryResultId);
            await _judgements.UpdateAsync(judgement, cancellationToken);
        }

        if (plan.ChangeCount > 0)
        {
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "tracker.ingest",
                    "TrackerJudgement",
                    $"Ingested {plan.Inserts.Count} new and {plan.Updates.Count} updated MIS assessment results.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    metadataJson: year),
                cancellationToken);
        }

        return Result.Success(new TrackerIngestResultDto(plan.Inserts.Count, plan.Updates.Count, plan.SkippedFormative));
    }
}

internal static class TrackerMapper
{
    public static TrackerGridDto ToDto(TrackerGrid grid) =>
        new(
            grid.TeachingGroupId,
            grid.TeachingGroupName,
            grid.AcademicYear,
            grid.Term,
            grid.Subjects,
            grid.Rows.Select(r => new TrackerPupilRowDto(
                r.PupilId,
                r.GivenName,
                r.FamilyName,
                r.YearGroup,
                r.KeyStage,
                r.Cells.Select(c => new TrackerCellDto(
                    c.PupilId,
                    c.Subject,
                    c.Outcome,
                    c.Source,
                    c.IsGap,
                    c.FromStatutoryFeed,
                    c.JudgementId)).ToList(),
                r.HasGap)).ToList(),
            grid.GapPupilCount);

    public static TrackerJudgementDto ToDto(TrackerJudgement judgement) =>
        new(
            judgement.Id,
            judgement.PupilId,
            judgement.Subject,
            judgement.AcademicYear,
            judgement.Term,
            judgement.Outcome,
            judgement.Source,
            judgement.IsGap);
}
