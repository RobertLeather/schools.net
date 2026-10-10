using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Domain.Analytics;

public sealed record SubjectPerformance(
    string KeyStage,
    string Subject,
    int Assessed,
    int OnTrackOrAbove,
    int Below,
    int WellBelow)
{
    public decimal? ProgressRate =>
        Assessed == 0 ? null : decimal.Round((decimal)OnTrackOrAbove / Assessed, 3);
}

public sealed record KeyStagePerformance(
    string KeyStage,
    int PupilCount,
    IReadOnlyList<SubjectPerformance> Subjects);

public sealed record InterventionCandidate(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string YearGroup,
    string KeyStage,
    string Subject,
    string CurrentGrade,
    string TargetGrade,
    string Status);

public sealed record SefGeneratedLine(
    string KeyStage,
    string Subject,
    string Judgement,
    int OnTrackOrAbove,
    int Assessed);

public sealed record AnalyticsSnapshot(
    string AcademicYear,
    string Checkpoint,
    IReadOnlyList<KeyStagePerformance> KeyStages,
    int OnTrackOrAbove,
    int Assessed,
    IReadOnlyList<InterventionCandidate> Candidates,
    IReadOnlyList<SefGeneratedLine> SefLines)
{
    public decimal? ProgressRate =>
        Assessed == 0 ? null : decimal.Round((decimal)OnTrackOrAbove / Assessed, 3);
}

/// <summary>
/// SECND-01: whole-school KS3–KS5 progress, intervention candidates, and generated SEF lines.
/// A subject is a strength at 75% on track or above, and an area for development below 60%.
/// </summary>
public static class AnalyticsSnapshotBuilder
{
    public const decimal StrengthRate = 0.75m;
    public const decimal DevelopmentRate = 0.60m;

    public static AnalyticsSnapshot Build(
        IReadOnlyList<Pupil> pupils,
        IReadOnlyList<ProgressRecord> records,
        IReadOnlyList<AnalyticsIntervention> interventions,
        string academicYear,
        string checkpoint)
    {
        ArgumentNullException.ThrowIfNull(pupils);
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(interventions);

        if (string.IsNullOrWhiteSpace(academicYear))
        {
            throw new ArgumentException("Academic year is required.", nameof(academicYear));
        }

        var year = academicYear.Trim();
        var point = ProgressCheckpoints.Normalise(checkpoint);
        if (!ProgressCheckpoints.IsValid(point))
        {
            throw new ArgumentException("Checkpoint is not recognised.", nameof(checkpoint));
        }

        var secondary = pupils
            .Where(p => !p.IsDeleted && SecondaryFramework.IsSecondaryYearGroup(p.YearGroup))
            .ToList();
        var pointRecords = records
            .Where(r =>
                string.Equals(r.AcademicYear, year, StringComparison.Ordinal)
                && string.Equals(r.Checkpoint, point, StringComparison.Ordinal))
            .ToList();
        var openKeys = interventions
            .Where(i => i.IsOpen && string.Equals(i.AcademicYear, year, StringComparison.Ordinal))
            .Select(i => (i.PupilId, Subject: i.Subject))
            .ToHashSet();

        var keyStages = new List<KeyStagePerformance>();
        var sefLines = new List<SefGeneratedLine>();
        var assessedTotal = 0;
        var onTrackTotal = 0;

        foreach (var keyStage in SecondaryKeyStages.All)
        {
            var cohort = secondary
                .Where(p => SecondaryFramework.KeyStageForYearGroup(p.YearGroup) == keyStage)
                .ToList();
            var cohortIds = cohort.Select(p => p.Id).ToHashSet();
            var cohortRecords = pointRecords.Where(r => cohortIds.Contains(r.PupilId)).ToList();
            var subjects = cohort.Count == 0 && cohortRecords.Count == 0
                ? []
                : ProgressSubjects.Core
                    .Concat(cohortRecords.Select(r => r.Subject))
                    .Distinct(StringComparer.Ordinal)
                    .Where(ProgressSubjects.IsValid)
                    .OrderBy(s => ProgressSubjects.All.ToList().IndexOf(s))
                    .ToList();

            var rows = new List<SubjectPerformance>();
            foreach (var subject in subjects)
            {
                var subjectRecords = cohortRecords
                    .Where(r => string.Equals(r.Subject, subject, StringComparison.Ordinal))
                    .GroupBy(r => r.PupilId)
                    .Select(g => g.OrderByDescending(r => r.UpdatedAt).First())
                    .ToList();
                var onTrack = subjectRecords.Count(r => ProgressStatuses.IsOnTrackOrAbove(r.Status));
                var below = subjectRecords.Count(r => r.Status == ProgressStatuses.Below);
                var wellBelow = subjectRecords.Count(r => r.Status == ProgressStatuses.WellBelow);
                rows.Add(new SubjectPerformance(keyStage, subject, subjectRecords.Count, onTrack, below, wellBelow));
                assessedTotal += subjectRecords.Count;
                onTrackTotal += onTrack;

                if (subjectRecords.Count == 0)
                {
                    continue;
                }

                var rate = (decimal)onTrack / subjectRecords.Count;
                if (rate >= StrengthRate)
                {
                    sefLines.Add(new SefGeneratedLine(
                        keyStage, subject, SefJudgements.Strength, onTrack, subjectRecords.Count));
                }
                else if (rate < DevelopmentRate)
                {
                    sefLines.Add(new SefGeneratedLine(
                        keyStage, subject, SefJudgements.AreaForDevelopment, onTrack, subjectRecords.Count));
                }
            }

            keyStages.Add(new KeyStagePerformance(keyStage, cohort.Count, rows));
        }

        var candidates = new List<InterventionCandidate>();
        foreach (var record in pointRecords.Where(r => r.NeedsIntervention))
        {
            if (openKeys.Contains((record.PupilId, record.Subject)))
            {
                continue;
            }

            var pupil = secondary.FirstOrDefault(p => p.Id == record.PupilId);
            if (pupil is null)
            {
                continue;
            }

            candidates.Add(new InterventionCandidate(
                pupil.Id,
                pupil.Name.GivenName,
                pupil.Name.FamilyName,
                SecondaryFramework.DisplayYearGroup(pupil.YearGroup),
                SecondaryFramework.KeyStageForYearGroup(pupil.YearGroup)!,
                record.Subject,
                record.CurrentGrade,
                record.TargetGrade,
                record.Status));
        }

        return new AnalyticsSnapshot(
            year,
            point,
            keyStages,
            onTrackTotal,
            assessedTotal,
            candidates
                .OrderBy(c => c.YearGroup)
                .ThenBy(c => c.FamilyName)
                .ThenBy(c => c.Subject)
                .ToList(),
            sefLines);
    }
}
