using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tracker;

namespace SchoolsNet.Application.Mat;

public sealed record GetMatDashboardQuery;

public sealed class GetMatDashboardHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IMatSchoolSnapshotReader _matSchools;
    private readonly IMatTrackerSnapshotReader _matTracker;

    public GetMatDashboardHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IMatSchoolSnapshotReader matSchools,
        IMatTrackerSnapshotReader matTracker)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _matSchools = matSchools;
        _matTracker = matTracker;
    }

    public async Task<Result<MatDashboardDto>> HandleAsync(
        GetMatDashboardQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.MatDashboardsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<MatDashboardDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewMatDashboard(_currentUser.Roles))
        {
            return Result.Failure<MatDashboardDto>(AppErrorCodes.Forbidden, "Not permitted to view MAT dashboards.");
        }

        if (_currentTenant.MatId is null)
        {
            return Result.Failure<MatDashboardDto>(AppErrorCodes.Forbidden, "MAT dashboard requires an assigned trust.");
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
                return new MatDashboardSchoolDto(
                    s.Slug,
                    s.Name,
                    s.PupilCount,
                    s.AttendanceRate,
                    s.PersistentAbsenceCount,
                    s.OpenBehaviourIncidents,
                    s.FsmEligibleCount,
                    snap?.PrimaryPupilCount ?? 0,
                    snap?.GapPupilCount ?? 0);
            })
            .ToList();

        var pupilCount = rows.Sum(r => r.PupilCount);
        var attendance = pupilCount == 0
            ? 0m
            : rows.Sum(r => r.AttendanceRate * r.PupilCount) / pupilCount;
        return Result.Success(new MatDashboardDto(
            from,
            to,
            rows.Count,
            pupilCount,
            attendance,
            rows.Sum(r => r.PersistentAbsenceCount),
            rows.Sum(r => r.OpenBehaviourIncidents),
            rows.Sum(r => r.GapPupilCount),
            rows));
    }
}
