using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Attendance;

public sealed record GetAttendanceTrendsQuery(
    DateOnly From,
    DateOnly To,
    Guid? TeachingGroupId,
    string? YearGroup);

public sealed class GetAttendanceTrendsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAttendanceRegisterRepository _registers;
    private readonly IAttendanceCodeRepository _codes;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;

    public GetAttendanceTrendsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAttendanceRegisterRepository registers,
        IAttendanceCodeRepository codes,
        ITeachingGroupRepository groups,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _codes = codes;
        _groups = groups;
        _pupils = pupils;
    }

    public async Task<Result<AttendanceTrendsDto>> HandleAsync(
        GetAttendanceTrendsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<AttendanceTrendsDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (query.To < query.From)
        {
            return Result.Failure<AttendanceTrendsDto>(AppErrorCodes.ValidationFailed, "The end date must be on or after the start date.");
        }

        var snapshot = await AttendanceAnalytics.LoadAsync(
            _registers,
            _codes,
            _groups,
            _pupils,
            query.From,
            query.To,
            query.TeachingGroupId,
            query.YearGroup,
            cancellationToken);

        return Result.Success(new AttendanceTrendsDto(
            query.From,
            query.To,
            snapshot.Pupils,
            snapshot.Groups,
            snapshot.Years));
    }
}

public sealed record GetInterventionsQuery(DateOnly From, DateOnly To, Guid? TeachingGroupId, string? YearGroup);

public sealed class GetInterventionsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAttendanceRegisterRepository _registers;
    private readonly IAttendanceCodeRepository _codes;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;

    public GetInterventionsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAttendanceRegisterRepository registers,
        IAttendanceCodeRepository codes,
        ITeachingGroupRepository groups,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _codes = codes;
        _groups = groups;
        _pupils = pupils;
    }

    public async Task<Result<IReadOnlyList<AttendanceInterventionDto>>> HandleAsync(
        GetInterventionsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<AttendanceInterventionDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (query.To < query.From)
        {
            return Result.Failure<IReadOnlyList<AttendanceInterventionDto>>(
                AppErrorCodes.ValidationFailed,
                "The end date must be on or after the start date.");
        }

        var full = await AttendanceAnalytics.LoadAsync(
            _registers,
            _codes,
            _groups,
            _pupils,
            query.From,
            query.To,
            query.TeachingGroupId,
            query.YearGroup,
            cancellationToken);

        var span = query.To.DayNumber - query.From.DayNumber + 1;
        var midpoint = query.From.AddDays(Math.Max(span / 2, 1));
        var earlierTo = midpoint.AddDays(-1);
        if (earlierTo < query.From)
        {
            earlierTo = query.From;
        }

        var earlier = await AttendanceAnalytics.LoadAsync(
            _registers,
            _codes,
            _groups,
            _pupils,
            query.From,
            earlierTo,
            query.TeachingGroupId,
            query.YearGroup,
            cancellationToken);
        var recent = await AttendanceAnalytics.LoadAsync(
            _registers,
            _codes,
            _groups,
            _pupils,
            midpoint,
            query.To,
            query.TeachingGroupId,
            query.YearGroup,
            cancellationToken);

        var earlierByPupil = earlier.Pupils.ToDictionary(p => p.PupilId);
        var recentByPupil = recent.Pupils.ToDictionary(p => p.PupilId);
        var flags = new List<AttendanceInterventionDto>();

        foreach (var pupil in full.Pupils)
        {
            var rate = new AttendanceRate(pupil.PresentSessions, pupil.PossibleSessions, pupil.Rate);
            if (AttendanceTrendCalculator.IsPersistentAbsence(rate))
            {
                flags.Add(new AttendanceInterventionDto(
                    pupil.PupilId,
                    pupil.GivenName,
                    pupil.FamilyName,
                    pupil.YearGroup,
                    "persistent_absence",
                    pupil.Rate,
                    null));
            }

            if (recentByPupil.TryGetValue(pupil.PupilId, out var rec)
                && earlierByPupil.TryGetValue(pupil.PupilId, out var ear))
            {
                var recentRate = new AttendanceRate(rec.PresentSessions, rec.PossibleSessions, rec.Rate);
                var earlierRate = new AttendanceRate(ear.PresentSessions, ear.PossibleSessions, ear.Rate);
                if (AttendanceTrendCalculator.IsDeclining(recentRate, earlierRate))
                {
                    flags.Add(new AttendanceInterventionDto(
                        pupil.PupilId,
                        pupil.GivenName,
                        pupil.FamilyName,
                        pupil.YearGroup,
                        "declining_trend",
                        rec.Rate,
                        ear.Rate));
                }
            }
        }

        return Result.Success<IReadOnlyList<AttendanceInterventionDto>>(
            flags.OrderBy(f => f.FamilyName).ThenBy(f => f.GivenName).ThenBy(f => f.Flag).ToList());
    }
}

public sealed record GetPupilAttendanceQuery(Guid PupilId, DateOnly? From, DateOnly? To);

public sealed class GetPupilAttendanceHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAttendanceRegisterRepository _registers;
    private readonly IAttendanceCodeRepository _codes;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;

    public GetPupilAttendanceHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAttendanceRegisterRepository registers,
        IAttendanceCodeRepository codes,
        ITeachingGroupRepository groups,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _codes = codes;
        _groups = groups;
        _pupils = pupils;
    }

    public async Task<Result<PupilAttendanceFeedDto>> HandleAsync(
        GetPupilAttendanceQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AttendanceAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<PupilAttendanceFeedDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var pupil = await _pupils.GetByIdAsync(query.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<PupilAttendanceFeedDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        var to = query.To ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var from = query.From ?? to.AddDays(-90);
        var codes = (await _codes.ListAsync(cancellationToken)).ToDictionary(c => c.Code, StringComparer.Ordinal);
        var registers = await _registers.ListForPupilsAsync([query.PupilId], from, to, cancellationToken);
        var groups = (await _groups.ListAsync(cancellationToken)).ToDictionary(g => g.Id);

        var meanings = new List<string>();
        var recent = new List<PupilAttendanceMarkViewDto>();
        foreach (var register in registers.OrderByDescending(r => r.SessionDate).ThenByDescending(r => r.Session))
        {
            var mark = register.Marks.FirstOrDefault(m => m.PupilId == query.PupilId);
            if (mark is null)
            {
                continue;
            }

            if (codes.TryGetValue(mark.Code, out var code))
            {
                meanings.Add(code.StatisticalMeaning);
            }

            recent.Add(new PupilAttendanceMarkViewDto(
                register.SessionDate,
                register.Session,
                mark.Code,
                mark.Notes,
                groups.TryGetValue(register.TeachingGroupId, out var group) ? group.Name : string.Empty));
        }

        var rate = AttendanceTrendCalculator.Calculate(
            AttendanceTrendCalculator.CountPresent(meanings),
            AttendanceTrendCalculator.CountPossible(meanings));

        return Result.Success(new PupilAttendanceFeedDto(
            query.PupilId,
            rate.PresentSessions,
            rate.PossibleSessions,
            rate.Rate,
            recent));
    }
}

internal static class AttendanceAnalytics
{
    public static async Task<(
            IReadOnlyList<PupilAttendanceRateDto> Pupils,
            IReadOnlyList<GroupAttendanceRateDto> Groups,
            IReadOnlyList<YearAttendanceRateDto> Years)>
        LoadAsync(
            IAttendanceRegisterRepository registers,
            IAttendanceCodeRepository codes,
            ITeachingGroupRepository groups,
            IPupilRepository pupils,
            DateOnly from,
            DateOnly to,
            Guid? teachingGroupId,
            string? yearGroup,
            CancellationToken cancellationToken)
    {
        var codeMap = (await codes.ListAsync(cancellationToken)).ToDictionary(c => c.Code, StringComparer.Ordinal);
        var groupList = await groups.ListAsync(cancellationToken);
        var groupMap = groupList.ToDictionary(g => g.Id);
        var registerList = await registers.ListAsync(from, to, teachingGroupId, cancellationToken);

        var pupilMeanings = new Dictionary<Guid, List<string>>();
        var groupMeanings = new Dictionary<Guid, List<string>>();
        foreach (var register in registerList)
        {
            if (!groupMap.TryGetValue(register.TeachingGroupId, out var group))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(yearGroup)
                && !string.Equals(group.YearGroup, yearGroup, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (var mark in register.Marks)
            {
                if (!codeMap.TryGetValue(mark.Code, out var code))
                {
                    continue;
                }

                if (!pupilMeanings.TryGetValue(mark.PupilId, out var pupilList))
                {
                    pupilList = [];
                    pupilMeanings[mark.PupilId] = pupilList;
                }

                pupilList.Add(code.StatisticalMeaning);

                if (!groupMeanings.TryGetValue(register.TeachingGroupId, out var gList))
                {
                    gList = [];
                    groupMeanings[register.TeachingGroupId] = gList;
                }

                gList.Add(code.StatisticalMeaning);
            }
        }

        var pupilRecords = await pupils.ListByIdsAsync(pupilMeanings.Keys, cancellationToken);
        if (!string.IsNullOrWhiteSpace(yearGroup))
        {
            pupilRecords = pupilRecords
                .Where(p => string.Equals(p.YearGroup, yearGroup, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var pupilDtos = pupilRecords
            .Select(p =>
            {
                var meanings = pupilMeanings.GetValueOrDefault(p.Id) ?? [];
                var rate = AttendanceTrendCalculator.Calculate(
                    AttendanceTrendCalculator.CountPresent(meanings),
                    AttendanceTrendCalculator.CountPossible(meanings));
                return new PupilAttendanceRateDto(
                    p.Id,
                    p.Name.GivenName,
                    p.Name.FamilyName,
                    p.YearGroup,
                    p.RegistrationGroup,
                    rate.PresentSessions,
                    rate.PossibleSessions,
                    rate.Rate);
            })
            .OrderBy(p => p.FamilyName)
            .ThenBy(p => p.GivenName)
            .ToList();

        var groupDtos = groupMeanings
            .Select(pair =>
            {
                groupMap.TryGetValue(pair.Key, out var group);
                var rate = AttendanceTrendCalculator.Calculate(
                    AttendanceTrendCalculator.CountPresent(pair.Value),
                    AttendanceTrendCalculator.CountPossible(pair.Value));
                return new GroupAttendanceRateDto(
                    pair.Key,
                    group?.Name ?? pair.Key.ToString(),
                    group?.YearGroup,
                    rate.PresentSessions,
                    rate.PossibleSessions,
                    rate.Rate);
            })
            .OrderBy(g => g.Name)
            .ToList();

        var yearDtos = pupilDtos
            .GroupBy(p => p.YearGroup ?? "—")
            .Select(g =>
            {
                var present = g.Sum(p => p.PresentSessions);
                var possible = g.Sum(p => p.PossibleSessions);
                var rate = AttendanceTrendCalculator.Calculate(present, possible);
                return new YearAttendanceRateDto(g.Key, rate.PresentSessions, rate.PossibleSessions, rate.Rate);
            })
            .OrderBy(y => y.YearGroup)
            .ToList();

        return (pupilDtos, groupDtos, yearDtos);
    }
}
