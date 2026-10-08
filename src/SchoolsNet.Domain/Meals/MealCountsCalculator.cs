namespace SchoolsNet.Domain.Meals;

public sealed record MealCountRow(DateOnly ServiceDate, string Choice, string Eligibility, int Count);

public sealed record MealReportSummary(
    IReadOnlyList<MealCountRow> Rows,
    IReadOnlyList<MealChoiceTotal> ByChoice,
    IReadOnlyList<MealEligibilityTotal> ByEligibility);

public sealed record MealChoiceTotal(string Choice, int Count);

public sealed record MealEligibilityTotal(string Eligibility, int Count);

/// <summary>MEAL-03: kitchen and finance counts by day, choice, and eligibility.</summary>
public static class MealCountsCalculator
{
    public static MealReportSummary Summarise(
        IEnumerable<MealRegister> registers,
        IReadOnlyDictionary<Guid, PupilMealEligibility> eligibilityByPupil)
    {
        ArgumentNullException.ThrowIfNull(registers);
        ArgumentNullException.ThrowIfNull(eligibilityByPupil);

        var rows = new Dictionary<(DateOnly Date, string Choice, string Eligibility), int>();
        foreach (var register in registers.Where(r => r.Status == MealRegisterStatuses.Taken))
        {
            foreach (var choice in register.Choices)
            {
                var eligibility = eligibilityByPupil.TryGetValue(choice.PupilId, out var record) &&
                                  record.IsActiveOn(register.ServiceDate)
                    ? record.Status
                    : MealEligibilityStatuses.None;
                var key = (register.ServiceDate, choice.Choice, eligibility);
                rows[key] = rows.GetValueOrDefault(key) + 1;
            }
        }

        var detail = rows
            .Select(kv => new MealCountRow(kv.Key.Date, kv.Key.Choice, kv.Key.Eligibility, kv.Value))
            .OrderBy(r => r.ServiceDate)
            .ThenBy(r => r.Choice)
            .ThenBy(r => r.Eligibility)
            .ToList();

        var byChoice = detail
            .GroupBy(r => r.Choice)
            .Select(g => new MealChoiceTotal(g.Key, g.Sum(x => x.Count)))
            .OrderBy(t => t.Choice)
            .ToList();

        var byEligibility = detail
            .GroupBy(r => r.Eligibility)
            .Select(g => new MealEligibilityTotal(g.Key, g.Sum(x => x.Count)))
            .OrderBy(t => t.Eligibility)
            .ToList();

        return new MealReportSummary(detail, byChoice, byEligibility);
    }
}
