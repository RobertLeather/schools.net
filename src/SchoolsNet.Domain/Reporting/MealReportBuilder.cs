using SchoolsNet.Domain.Meals;

namespace SchoolsNet.Domain.Reporting;

/// <summary>RPT-01: meals operational report from live meal registers (MEAL-03).</summary>
public static class MealReportBuilder
{
    public static ReportResult Build(
        ReportPeriod period,
        IReadOnlyList<MealRegister> registers,
        IReadOnlyDictionary<Guid, PupilMealEligibility> eligibilityByPupil)
    {
        var summary = MealCountsCalculator.Summarise(registers, eligibilityByPupil);
        var tables = new List<ReportTable>
        {
            new(
                "By choice",
                [
                    new ReportColumn("choice", "Choice"),
                    new ReportColumn("count", "Count")
                ],
                summary.ByChoice.Select(c => (IReadOnlyList<string>)[c.Choice, c.Count.ToString()]).ToList()),
            new(
                "By eligibility",
                [
                    new ReportColumn("eligibility", "Eligibility"),
                    new ReportColumn("count", "Count")
                ],
                summary.ByEligibility.Select(e => (IReadOnlyList<string>)[e.Eligibility, e.Count.ToString()]).ToList()),
            new(
                "Daily counts",
                [
                    new ReportColumn("serviceDate", "Service date"),
                    new ReportColumn("choice", "Choice"),
                    new ReportColumn("eligibility", "Eligibility"),
                    new ReportColumn("count", "Count")
                ],
                summary.Rows
                    .Select(r => (IReadOnlyList<string>)
                    [
                        r.ServiceDate.ToString("yyyy-MM-dd"),
                        r.Choice,
                        r.Eligibility,
                        r.Count.ToString()
                    ])
                    .ToList())
        };

        return new ReportResult(
            ReportIds.Meals,
            "Meals report",
            ReportCategories.Operational,
            period.From,
            period.To,
            includedSensitiveFields: false,
            tables);
    }
}
