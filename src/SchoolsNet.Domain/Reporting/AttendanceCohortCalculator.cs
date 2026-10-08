using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Reporting;

public sealed record PupilAttendanceSnapshot(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? YearGroup,
    string? RegistrationGroup,
    int PresentSessions,
    int PossibleSessions,
    decimal Rate);

public sealed record YearAttendanceSnapshot(
    string YearGroup,
    int PresentSessions,
    int PossibleSessions,
    decimal Rate);

public sealed record AttendanceCohortSnapshot(
    AttendanceRate Overall,
    IReadOnlyList<PupilAttendanceSnapshot> Pupils,
    IReadOnlyList<YearAttendanceSnapshot> Years);

public static class AttendanceCohortCalculator
{
    public static AttendanceCohortSnapshot Calculate(
        IEnumerable<AttendanceRegister> registers,
        IReadOnlyDictionary<string, AttendanceCode> codes,
        IReadOnlyList<Pupil> pupils,
        IReadOnlyList<TeachingGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(registers);
        ArgumentNullException.ThrowIfNull(codes);
        ArgumentNullException.ThrowIfNull(pupils);
        ArgumentNullException.ThrowIfNull(groups);

        var pupilMeanings = new Dictionary<Guid, List<string>>();
        foreach (var register in registers)
        {
            foreach (var mark in register.Marks)
            {
                if (!codes.TryGetValue(mark.Code, out var code))
                {
                    continue;
                }

                if (!pupilMeanings.TryGetValue(mark.PupilId, out var list))
                {
                    list = [];
                    pupilMeanings[mark.PupilId] = list;
                }

                list.Add(code.StatisticalMeaning);
            }
        }

        var pupilById = pupils.ToDictionary(p => p.Id);
        var pupilSnapshots = pupilMeanings
            .Select(pair =>
            {
                pupilById.TryGetValue(pair.Key, out var pupil);
                var rate = AttendanceTrendCalculator.Calculate(
                    AttendanceTrendCalculator.CountPresent(pair.Value),
                    AttendanceTrendCalculator.CountPossible(pair.Value));
                return new PupilAttendanceSnapshot(
                    pair.Key,
                    pupil?.Name.GivenName ?? string.Empty,
                    pupil?.Name.FamilyName ?? string.Empty,
                    pupil?.YearGroup,
                    pupil?.RegistrationGroup,
                    rate.PresentSessions,
                    rate.PossibleSessions,
                    rate.Rate);
            })
            .OrderBy(p => p.FamilyName)
            .ThenBy(p => p.GivenName)
            .ToList();

        var years = pupilSnapshots
            .GroupBy(p => p.YearGroup ?? "—")
            .Select(g =>
            {
                var present = g.Sum(p => p.PresentSessions);
                var possible = g.Sum(p => p.PossibleSessions);
                var rate = AttendanceTrendCalculator.Calculate(present, possible);
                return new YearAttendanceSnapshot(g.Key, rate.PresentSessions, rate.PossibleSessions, rate.Rate);
            })
            .OrderBy(y => y.YearGroup)
            .ToList();

        var overall = AttendanceTrendCalculator.Calculate(
            pupilSnapshots.Sum(p => p.PresentSessions),
            pupilSnapshots.Sum(p => p.PossibleSessions));

        return new AttendanceCohortSnapshot(overall, pupilSnapshots, years);
    }
}
