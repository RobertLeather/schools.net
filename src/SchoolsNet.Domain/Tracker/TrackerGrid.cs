using SchoolsNet.Domain.Assessments;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Tracker;

public sealed record TrackerCell(
    Guid PupilId,
    string Subject,
    string? Outcome,
    string? Source,
    bool IsGap,
    bool FromStatutoryFeed,
    Guid? JudgementId);

public sealed record TrackerPupilRow(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? YearGroup,
    string KeyStage,
    IReadOnlyList<TrackerCell> Cells,
    bool HasGap);

public sealed record TrackerGrid(
    Guid? TeachingGroupId,
    string TeachingGroupName,
    string AcademicYear,
    string Term,
    IReadOnlyList<string> Subjects,
    IReadOnlyList<TrackerPupilRow> Rows,
    int GapPupilCount);

/// <summary>PT-01 / PT-02: class tracker with latest judgements and statutory feed fallback.</summary>
public static class TrackerGridBuilder
{
    public static TrackerGrid Build(
        TeachingGroup? group,
        IReadOnlyList<Pupil> pupils,
        IReadOnlyList<TrackerJudgement> judgements,
        IReadOnlyList<StatutoryAssessmentResult> statutory,
        string academicYear,
        string term)
    {
        ArgumentNullException.ThrowIfNull(pupils);
        ArgumentNullException.ThrowIfNull(judgements);
        ArgumentNullException.ThrowIfNull(statutory);

        var year = string.IsNullOrWhiteSpace(academicYear)
            ? throw new ArgumentException("Academic year is required.", nameof(academicYear))
            : academicYear.Trim();
        var requestedTerm = TrackerTerms.Normalise(term);

        var primary = pupils
            .Where(p => !p.IsDeleted && TrackerFramework.IsPrimaryYearGroup(p.YearGroup))
            .OrderBy(p => p.Name.FamilyName)
            .ThenBy(p => p.Name.GivenName)
            .ToList();

        var subjects = primary
            .SelectMany(p => TrackerFramework.SubjectsForYearGroup(p.YearGroup))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => TrackerSubjects.All.ToList().IndexOf(s))
            .ToList();
        if (subjects.Count == 0)
        {
            subjects = [.. TrackerSubjects.Core];
        }

        var mappings = statutory
            .Select(StatutoryTrackerMapper.Map)
            .Where(m => m is not null && string.Equals(m.AcademicYear, year, StringComparison.OrdinalIgnoreCase))
            .Cast<TrackerFeedMapping>()
            .ToList();

        var rows = new List<TrackerPupilRow>();
        foreach (var pupil in primary)
        {
            var keyStage = TrackerFramework.KeyStageForYearGroup(pupil.YearGroup)!;
            var pupilSubjects = TrackerFramework.SubjectsForYearGroup(pupil.YearGroup);
            var cells = subjects.Select(subject =>
            {
                if (!pupilSubjects.Contains(subject, StringComparer.OrdinalIgnoreCase))
                {
                    return new TrackerCell(pupil.Id, subject, null, null, false, false, null);
                }

                var resolved = Resolve(pupil.Id, subject, year, requestedTerm, judgements, mappings);
                return resolved;
            }).ToList();

            rows.Add(new TrackerPupilRow(
                pupil.Id,
                pupil.Name.GivenName,
                pupil.Name.FamilyName,
                TrackerFramework.DisplayYearGroup(pupil.YearGroup),
                keyStage,
                cells,
                cells.Any(c => c.IsGap)));
        }

        return new TrackerGrid(
            group?.Id,
            group?.Name ?? "All primary pupils",
            year,
            requestedTerm,
            subjects,
            rows,
            rows.Count(r => r.HasGap));
    }

    public static TrackerCell Resolve(
        Guid pupilId,
        string subject,
        string academicYear,
        string term,
        IReadOnlyList<TrackerJudgement> judgements,
        IReadOnlyList<TrackerFeedMapping> mappings)
    {
        var subjectKey = TrackerSubjects.Normalise(subject);
        var forPupil = judgements
            .Where(j =>
                j.PupilId == pupilId
                && string.Equals(j.Subject, subjectKey, StringComparison.OrdinalIgnoreCase)
                && string.Equals(j.AcademicYear, academicYear, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var termMatch = forPupil.FirstOrDefault(j =>
            string.Equals(j.Term, term, StringComparison.OrdinalIgnoreCase));
        var latest = termMatch ?? forPupil.OrderByDescending(j => j.UpdatedAt).FirstOrDefault();
        if (latest is not null)
        {
            return new TrackerCell(
                pupilId,
                subjectKey,
                latest.Outcome,
                latest.Source,
                latest.IsGap,
                latest.Source == TrackerSources.Statutory,
                latest.Id);
        }

        var mapped = mappings.FirstOrDefault(m =>
            m.PupilId == pupilId
            && string.Equals(m.Subject, subjectKey, StringComparison.OrdinalIgnoreCase));
        if (mapped is null)
        {
            return new TrackerCell(pupilId, subjectKey, null, null, false, false, null);
        }

        return new TrackerCell(
            pupilId,
            subjectKey,
            mapped.Outcome,
            TrackerSources.Statutory,
            TrackerOutcomes.IsBelowExpected(mapped.Outcome),
            true,
            null);
    }
}
