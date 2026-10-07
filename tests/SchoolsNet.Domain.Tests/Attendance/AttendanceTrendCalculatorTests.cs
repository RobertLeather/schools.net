using SchoolsNet.Domain.Attendance;

namespace SchoolsNet.Domain.Tests.Attendance;

public sealed class AttendanceTrendCalculatorTests
{
    [Fact]
    public void Calculate_returns_zero_rate_when_no_possible_sessions()
    {
        var rate = AttendanceTrendCalculator.Calculate(0, 0);

        Assert.Equal(0, rate.PresentSessions);
        Assert.Equal(0, rate.PossibleSessions);
        Assert.Equal(0m, rate.Rate);
        Assert.False(AttendanceTrendCalculator.IsPersistentAbsence(rate));
    }

    [Fact]
    public void Persistent_absence_is_below_90_percent()
    {
        var ok = AttendanceTrendCalculator.Calculate(18, 20);
        var pa = AttendanceTrendCalculator.Calculate(17, 20);

        Assert.Equal(0.90m, ok.Rate);
        Assert.False(AttendanceTrendCalculator.IsPersistentAbsence(ok));
        Assert.True(AttendanceTrendCalculator.IsPersistentAbsence(pa));
    }

    [Fact]
    public void Declining_trend_requires_five_point_drop()
    {
        var earlier = AttendanceTrendCalculator.Calculate(19, 20);
        var recent = AttendanceTrendCalculator.Calculate(16, 20);

        Assert.True(AttendanceTrendCalculator.IsDeclining(recent, earlier));
        Assert.False(AttendanceTrendCalculator.IsDeclining(earlier, recent));
    }

    [Fact]
    public void Present_and_possible_counts_use_statistical_meanings()
    {
        string[] meanings =
        [
            AttendanceStatisticalMeanings.Present,
            AttendanceStatisticalMeanings.ApprovedEducationalActivity,
            AttendanceStatisticalMeanings.AuthorisedAbsence,
            AttendanceStatisticalMeanings.NotRequired
        ];

        Assert.Equal(2, AttendanceTrendCalculator.CountPresent(meanings));
        Assert.Equal(3, AttendanceTrendCalculator.CountPossible(meanings));
    }
}
