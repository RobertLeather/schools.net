using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Reporting;

/// <summary>Authorised report execution recorded in the school database (RPT-04, SEC-05).</summary>
public sealed class ReportRun : AggregateRoot
{
    public string ReportId { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public DateOnly PeriodFrom { get; private set; }
    public DateOnly PeriodTo { get; private set; }
    public string Format { get; private set; } = null!;
    public int RowCount { get; private set; }
    public bool IncludedSensitiveFields { get; private set; }
    public Guid RunByUserId { get; private set; }
    public DateTimeOffset RunAt { get; private set; }

    private ReportRun()
    {
    }

    private ReportRun(
        Guid id,
        string reportId,
        string category,
        DateOnly periodFrom,
        DateOnly periodTo,
        string format,
        int rowCount,
        bool includedSensitiveFields,
        Guid runByUserId) : base(id)
    {
        ReportId = reportId;
        Category = category;
        PeriodFrom = periodFrom;
        PeriodTo = periodTo;
        Format = format;
        RowCount = rowCount;
        IncludedSensitiveFields = includedSensitiveFields;
        RunByUserId = runByUserId;
        RunAt = DateTimeOffset.UtcNow;
    }

    public static ReportRun Record(
        string reportId,
        string category,
        DateOnly from,
        DateOnly to,
        string format,
        int rowCount,
        bool includedSensitiveFields,
        Guid runByUserId)
    {
        if (runByUserId == Guid.Empty)
        {
            throw new ArgumentException("Run-by user id is required.", nameof(runByUserId));
        }

        if (rowCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rowCount));
        }

        var period = ReportPeriod.Create(from, to);
        var normalisedFormat = ReportExportFormats.Normalise(format);
        if (!ReportExportFormats.IsValid(normalisedFormat))
        {
            throw new ArgumentException("Export format is not recognised.", nameof(format));
        }

        var run = new ReportRun(
            Guid.CreateVersion7(),
            ReportIds.Normalise(reportId),
            ReportCategories.Normalise(category),
            period.From,
            period.To,
            normalisedFormat,
            rowCount,
            includedSensitiveFields,
            runByUserId);
        run.Raise(new ReportRunRecorded(run.Id, run.ReportId, run.Format, run.RunByUserId));
        return run;
    }
}
