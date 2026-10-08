namespace SchoolsNet.Domain.Reporting;

public readonly record struct ReportPeriod(DateOnly From, DateOnly To)
{
    public static ReportPeriod Create(DateOnly from, DateOnly to)
    {
        if (to < from)
        {
            throw new ArgumentException("The end date must be on or after the start date.");
        }

        return new ReportPeriod(from, to);
    }

    public (ReportPeriod Earlier, ReportPeriod Recent) SplitHalves()
    {
        var span = To.DayNumber - From.DayNumber + 1;
        var midpoint = From.AddDays(Math.Max(span / 2, 1));
        var earlierTo = midpoint.AddDays(-1);
        if (earlierTo < From)
        {
            earlierTo = From;
        }

        return (new ReportPeriod(From, earlierTo), new ReportPeriod(midpoint, To));
    }
}
