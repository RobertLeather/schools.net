using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Safeguarding;

namespace SchoolsNet.Domain.Statutory;

/// <summary>STAT-01 / STAT-04 / STAT-05: map live MIS entities into census snapshots.</summary>
public static class CensusCollector
{
    public static IReadOnlyList<CensusPupilSnapshot> CollectPupils(
        IEnumerable<Pupil> pupils,
        IReadOnlyDictionary<Guid, PupilMealEligibility> eligibility,
        IReadOnlyList<AttendanceRegister> registers,
        IReadOnlyDictionary<string, AttendanceCode> codes,
        IReadOnlyDictionary<Guid, IReadOnlyList<SendPlan>> sendPlans,
        DateOnly from,
        DateOnly to)
    {
        ArgumentNullException.ThrowIfNull(pupils);
        ArgumentNullException.ThrowIfNull(eligibility);
        ArgumentNullException.ThrowIfNull(registers);
        ArgumentNullException.ThrowIfNull(codes);
        ArgumentNullException.ThrowIfNull(sendPlans);

        var snapshots = new List<CensusPupilSnapshot>();
        foreach (var pupil in pupils.Where(p => !p.IsDeleted))
        {
            var (possible, attended) = CountSessions(pupil.Id, registers, codes, from, to);
            eligibility.TryGetValue(pupil.Id, out var meal);
            var fsm = meal is not null && meal.IsActiveOn(to) ? meal.Status : MealEligibilityStatuses.None;
            var send = sendPlans.TryGetValue(pupil.Id, out var plans)
                ? plans.Select(p => p.PlanType).FirstOrDefault()
                : pupil.SendFlags;

            snapshots.Add(new CensusPupilSnapshot(
                pupil.Id,
                pupil.Name.GivenName,
                pupil.Name.FamilyName,
                pupil.Upn,
                pupil.DateOfBirth,
                pupil.YearGroup,
                pupil.RegistrationGroup,
                pupil.Status,
                fsm,
                possible,
                attended,
                send));
        }

        return snapshots;
    }

    public static IReadOnlyList<CensusStaffSnapshot> CollectStaff(IEnumerable<StaffMember> staff)
    {
        ArgumentNullException.ThrowIfNull(staff);
        return staff
            .Where(s => !s.IsDeleted)
            .Select(s => new CensusStaffSnapshot(
                s.Id,
                s.Name.GivenName,
                s.Name.FamilyName,
                s.StaffCode,
                s.StartDate,
                s.EmploymentStatus,
                s.Email))
            .ToList();
    }

    private static (int Possible, int Attended) CountSessions(
        Guid pupilId,
        IReadOnlyList<AttendanceRegister> registers,
        IReadOnlyDictionary<string, AttendanceCode> codes,
        DateOnly from,
        DateOnly to)
    {
        var possible = 0;
        var attended = 0;
        foreach (var register in registers.Where(r => r.SessionDate >= from && r.SessionDate <= to))
        {
            var mark = register.Marks.FirstOrDefault(m => m.PupilId == pupilId);
            if (mark is null || !codes.TryGetValue(mark.Code, out var code))
            {
                continue;
            }

            if (code.CountsAsPossible)
            {
                possible++;
            }

            if (code.CountsAsPresent)
            {
                attended++;
            }
        }

        return (possible, attended);
    }
}
