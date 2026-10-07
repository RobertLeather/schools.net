namespace SchoolsNet.Domain.Attendance;

/// <summary>ATT-03 / ATT-04: attendance rates, persistent absence, and declining trends.</summary>
public static class AttendanceTrendCalculator
{
    public const decimal PersistentAbsenceThreshold = 0.90m;
    public const decimal DecliningDrop = 0.05m;

    public static AttendanceRate Calculate(int presentSessions, int possibleSessions)
    {
        if (presentSessions < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(presentSessions));
        }

        if (possibleSessions < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(possibleSessions));
        }

        if (possibleSessions == 0)
        {
            return new AttendanceRate(0, 0, 0m);
        }

        var rate = decimal.Round((decimal)presentSessions / possibleSessions, 4, MidpointRounding.AwayFromZero);
        return new AttendanceRate(presentSessions, possibleSessions, rate);
    }

    public static int CountPresent(IEnumerable<string> meanings) =>
        meanings.Count(AttendanceStatisticalMeanings.CountsAsPresent);

    public static int CountPossible(IEnumerable<string> meanings) =>
        meanings.Count(AttendanceStatisticalMeanings.CountsAsPossible);

    public static bool IsPersistentAbsence(AttendanceRate rate) =>
        rate.PossibleSessions > 0 && rate.Rate < PersistentAbsenceThreshold;

    public static bool IsDeclining(AttendanceRate recent, AttendanceRate earlier) =>
        recent.PossibleSessions > 0
        && earlier.PossibleSessions > 0
        && earlier.Rate - recent.Rate >= DecliningDrop;
}

public readonly record struct AttendanceRate(int PresentSessions, int PossibleSessions, decimal Rate);
