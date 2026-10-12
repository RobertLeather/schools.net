using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Reporting;
using SchoolsNet.Domain.Statutory;
using SchoolsNet.Domain.Tracker;

namespace SchoolsNet.Application.Tracker;

public sealed record GetRoleHomeQuery;

public sealed class GetRoleHomeHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;
    private readonly ITeachingGroupRepository _groups;
    private readonly IAttendanceRegisterRepository _registers;
    private readonly IAttendanceCodeRepository _codes;
    private readonly IBehaviourIncidentRepository _incidents;
    private readonly ICensusReturnRepository _census;
    private readonly IPupilMealEligibilityRepository _eligibility;
    private readonly ITrackerJudgementRepository _judgements;
    private readonly IStatutoryAssessmentRepository _statutory;
    private readonly IMatSchoolSnapshotReader _matSchools;
    private readonly IMatTrackerSnapshotReader _matTracker;

    public GetRoleHomeHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils,
        ITeachingGroupRepository groups,
        IAttendanceRegisterRepository registers,
        IAttendanceCodeRepository codes,
        IBehaviourIncidentRepository incidents,
        ICensusReturnRepository census,
        IPupilMealEligibilityRepository eligibility,
        ITrackerJudgementRepository judgements,
        IStatutoryAssessmentRepository statutory,
        IMatSchoolSnapshotReader matSchools,
        IMatTrackerSnapshotReader matTracker)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
        _groups = groups;
        _registers = registers;
        _codes = codes;
        _incidents = incidents;
        _census = census;
        _eligibility = eligibility;
        _judgements = judgements;
        _statutory = statutory;
        _matSchools = matSchools;
        _matTracker = matTracker;
    }

    public async Task<Result<RoleHomeDto>> HandleAsync(
        GetRoleHomeQuery query,
        CancellationToken cancellationToken = default)
    {
        var ready = RequestGuard.Ready(_currentTenant, _currentUser);
        if (ready is not null)
        {
            return Result.Failure<RoleHomeDto>(ready.ErrorCode!, ready.ErrorMessage!);
        }

        var view = AccessPolicies.PrimaryRoleView(_currentUser.Roles);
        return view switch
        {
            RoleViews.Mat => await MatHomeAsync(cancellationToken),
            RoleViews.Slt => await SltHomeAsync(cancellationToken),
            RoleViews.Sbm => await SbmHomeAsync(cancellationToken),
            _ => await TeacherHomeAsync(view, cancellationToken)
        };
    }

    private async Task<Result<RoleHomeDto>> TeacherHomeAsync(string view, CancellationToken cancellationToken)
    {
        var (grid, openIncidents) = await LoadSchoolSignalsAsync(cancellationToken);
        var links = new List<RoleHomeLinkDto>
        {
            new("/mis/attendance", "NavAttendance"),
            new("/mis/behaviour", "NavBehaviour"),
            new("/mis/pupils", "NavPupils"),
            new("/mis/tracker", "NavTracker"),
            new("/mis/progress", "NavProgress")
        };
        var metrics = new List<RoleHomeMetricDto>
        {
            new("TrackerGapPupils", grid.GapPupilCount.ToString()),
            new("OpenIncidents", openIncidents.ToString()),
            new("PrimaryPupils", grid.Rows.Count.ToString())
        };
        var alerts = grid.Rows
            .Where(r => r.HasGap)
            .Take(5)
            .Select(r => new RoleHomeAlertDto(
                "TrackerGapAlert",
                $"{r.FamilyName}, {r.GivenName}: {string.Join(", ", r.Cells.Where(c => c.IsGap).Select(c => c.Subject))}"))
            .ToList();
        return Result.Success(new RoleHomeDto(view, links, metrics, alerts, []));
    }

    private async Task<Result<RoleHomeDto>> SbmHomeAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var census = await _census.ListAsync(null, cancellationToken);
        var outstanding = census.Count(r => r.Status != CensusReturnStatuses.Submitted);
        var eligibility = await _eligibility.ListAsync(cancellationToken);
        var fsm = eligibility.Count(e => e.IsActiveOn(today) && MealEligibilityStatuses.CountsAsFree(e.Status));
        var links = new List<RoleHomeLinkDto>
        {
            new("/mis/returns", "NavReturns"),
            new("/mis/meals", "NavMeals"),
            new("/mis/staff", "NavStaff"),
            new("/mis/exams", "NavExams"),
            new("/mis/settings", "NavSettings")
        };
        var metrics = new List<RoleHomeMetricDto>
        {
            new("CensusOutstanding", outstanding.ToString()),
            new("FsmEligible", fsm.ToString())
        };
        var alerts = new List<RoleHomeAlertDto>();
        if (outstanding > 0)
        {
            alerts.Add(new RoleHomeAlertDto("CensusOutstandingAlert", outstanding.ToString()));
        }

        return Result.Success(new RoleHomeDto(RoleViews.Sbm, links, metrics, alerts, []));
    }

    private async Task<Result<RoleHomeDto>> SltHomeAsync(CancellationToken cancellationToken)
    {
        var (grid, openIncidents) = await LoadSchoolSignalsAsync(cancellationToken);
        var to = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var from = to.AddDays(-30);
        var pupils = await _pupils.ListAsync(cancellationToken);
        var groups = await _groups.ListAsync(cancellationToken);
        var codes = (await _codes.ListAsync(cancellationToken)).ToDictionary(c => c.Code, StringComparer.Ordinal);
        var registers = await _registers.ListAsync(from, to, null, cancellationToken);
        var attendance = AttendanceCohortCalculator.Calculate(registers, codes, pupils, groups);
        var persistent = attendance.Pupils.Count(p =>
            AttendanceTrendCalculator.IsPersistentAbsence(
                new AttendanceRate(p.PresentSessions, p.PossibleSessions, p.Rate)));

        var links = new List<RoleHomeLinkDto>
        {
            new("/mis/attendance/trends", "Trends"),
            new("/mis/behaviour", "NavBehaviour"),
            new("/mis/tracker", "NavTracker"),
            new("/mis/analytics", "NavAnalytics"),
            new("/mis/reports", "NavReports")
        };
        var metrics = new List<RoleHomeMetricDto>
        {
            new("AttendanceRate", $"{decimal.Round(attendance.Overall.Rate * 100m, 1)}%"),
            new("PersistentAbsence", persistent.ToString()),
            new("OpenIncidents", openIncidents.ToString()),
            new("TrackerGapPupils", grid.GapPupilCount.ToString())
        };
        var alerts = new List<RoleHomeAlertDto>();
        if (persistent > 0)
        {
            alerts.Add(new RoleHomeAlertDto("PersistentAbsenceAlert", persistent.ToString()));
        }

        if (grid.GapPupilCount > 0)
        {
            alerts.Add(new RoleHomeAlertDto("TrackerGapAlert", grid.GapPupilCount.ToString()));
        }

        if (openIncidents > 0)
        {
            alerts.Add(new RoleHomeAlertDto("OpenIncidentsAlert", openIncidents.ToString()));
        }

        return Result.Success(new RoleHomeDto(RoleViews.Slt, links, metrics, alerts, []));
    }

    private async Task<Result<RoleHomeDto>> MatHomeAsync(CancellationToken cancellationToken)
    {
        if (_currentTenant.MatId is null)
        {
            return Result.Failure<RoleHomeDto>(
                AppErrorCodes.Forbidden, "MAT dashboard requires an assigned trust.");
        }

        var to = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var from = to.AddDays(-30);
        var year = TrackerCalendar.CurrentAcademicYear(DateTimeOffset.UtcNow);
        var term = TrackerCalendar.CurrentTerm(DateTimeOffset.UtcNow);
        var schools = await _matSchools.ReadAsync(_currentTenant.MatId.Value, from, to, cancellationToken);
        var tracker = await _matTracker.ReadAsync(_currentTenant.MatId.Value, year, term, cancellationToken);
        var trackerBySlug = tracker.ToDictionary(s => s.Slug, StringComparer.OrdinalIgnoreCase);

        var rows = schools
            .OrderBy(s => s.Name)
            .Select(s =>
            {
                trackerBySlug.TryGetValue(s.Slug, out var snap);
                return new MatSchoolHomeDto(
                    s.Slug,
                    s.Name,
                    snap?.PrimaryPupilCount ?? 0,
                    s.AttendanceRate,
                    s.OpenBehaviourIncidents,
                    snap?.GapPupilCount ?? 0);
            })
            .ToList();

        var links = new List<RoleHomeLinkDto>
        {
            new("/mis/mat", "NavMat"),
            new("/mis/reports", "NavReports"),
            new("/mis/tracker", "NavTracker")
        };
        var metrics = new List<RoleHomeMetricDto>
        {
            new("TrustSchools", rows.Count.ToString()),
            new("TrackerGapPupils", rows.Sum(r => r.GapPupilCount).ToString()),
            new("OpenIncidents", rows.Sum(r => r.OpenIncidents).ToString())
        };
        return Result.Success(new RoleHomeDto(RoleViews.Mat, links, metrics, [], rows));
    }

    private async Task<(TrackerGrid Grid, int OpenIncidents)> LoadSchoolSignalsAsync(
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var year = TrackerCalendar.CurrentAcademicYear(now);
        var term = TrackerCalendar.CurrentTerm(now);
        var pupils = await _pupils.ListAsync(cancellationToken);
        var judgements = await _judgements.ListAsync(year, null, null, cancellationToken);
        var statutory = await _statutory.ListAsync(null, null, year, cancellationToken);
        var grid = TrackerGridBuilder.Build(null, pupils, judgements, statutory, year, term);
        var from = DateOnly.FromDateTime(now.UtcDateTime.Date).AddDays(-30);
        var to = DateOnly.FromDateTime(now.UtcDateTime.Date);
        var incidents = await _incidents.ListAsync(from, to, null, null, null, cancellationToken);
        var open = incidents.Count(i => i.Status == IncidentStatuses.Open);
        return (grid, open);
    }
}
