using SchoolsNet.Domain.Assessments;

namespace SchoolsNet.Domain.Tracker;

/// <summary>PT-03 / ASM-03: apply statutory results onto Tracker without overwriting formative judgements.</summary>
public static class TrackerIngestor
{
    public static TrackerIngestPlan Plan(
        IReadOnlyList<StatutoryAssessmentResult> results,
        IReadOnlyList<TrackerJudgement> existing,
        Guid recordedByUserId)
    {
        ArgumentNullException.ThrowIfNull(results);
        ArgumentNullException.ThrowIfNull(existing);

        var inserts = new List<TrackerFeedMapping>();
        var updates = new List<(TrackerJudgement Judgement, TrackerFeedMapping Mapping)>();
        var skippedFormative = 0;

        foreach (var mapping in results.Select(StatutoryTrackerMapper.Map).Where(m => m is not null).Cast<TrackerFeedMapping>())
        {
            var match = existing.FirstOrDefault(j =>
                j.PupilId == mapping.PupilId
                && string.Equals(j.Subject, mapping.Subject, StringComparison.OrdinalIgnoreCase)
                && string.Equals(j.AcademicYear, mapping.AcademicYear, StringComparison.OrdinalIgnoreCase)
                && string.Equals(j.Term, mapping.Term, StringComparison.OrdinalIgnoreCase));

            if (match is null)
            {
                inserts.Add(mapping);
                continue;
            }

            if (match.Source == TrackerSources.Formative)
            {
                skippedFormative++;
                continue;
            }

            if (match.Outcome == mapping.Outcome && match.StatutoryResultId == mapping.StatutoryResultId)
            {
                continue;
            }

            updates.Add((match, mapping));
        }

        return new TrackerIngestPlan(inserts, updates, skippedFormative, recordedByUserId);
    }

    public static IReadOnlyList<TrackerJudgement> ApplyInserts(TrackerIngestPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.Inserts
            .Select(m => TrackerJudgement.Record(
                m.PupilId,
                m.Subject,
                m.AcademicYear,
                m.Term,
                m.Outcome,
                TrackerSources.Statutory,
                plan.RecordedByUserId,
                m.StatutoryResultId))
            .ToList();
    }
}

public sealed record TrackerIngestPlan(
    IReadOnlyList<TrackerFeedMapping> Inserts,
    IReadOnlyList<(TrackerJudgement Judgement, TrackerFeedMapping Mapping)> Updates,
    int SkippedFormative,
    Guid RecordedByUserId)
{
    public int ChangeCount => Inserts.Count + Updates.Count;
}
