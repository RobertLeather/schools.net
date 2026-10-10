using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Progress;

public sealed record ProgressCell(
    Guid PupilId,
    string Subject,
    string? CurrentGrade,
    string? TargetGrade,
    string? Effort,
    string? Status,
    bool NeedsIntervention,
    Guid? RecordId);

public sealed record ProgressPupilRow(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string YearGroup,
    string KeyStage,
    IReadOnlyList<ProgressCell> Cells,
    bool NeedsIntervention);

public sealed record ProgressBoard(
    string AcademicYear,
    string Checkpoint,
    string? YearGroup,
    string? Subject,
    IReadOnlyList<string> Subjects,
    IReadOnlyList<ProgressPupilRow> Rows,
    int InterventionPupilCount);

/// <summary>SECND-02: in-year progress across subjects and year groups.</summary>
public static class ProgressBoardBuilder
{
    public static ProgressBoard Build(
        IReadOnlyList<Pupil> pupils,
        IReadOnlyList<ProgressRecord> records,
        string academicYear,
        string checkpoint,
        string? yearGroup,
        string? subject)
    {
        ArgumentNullException.ThrowIfNull(pupils);
        ArgumentNullException.ThrowIfNull(records);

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

        string? subjectFilter = null;
        if (!string.IsNullOrWhiteSpace(subject))
        {
            subjectFilter = ProgressSubjects.Normalise(subject);
            if (!ProgressSubjects.IsValid(subjectFilter))
            {
                throw new ArgumentException("Subject is not recognised.", nameof(subject));
            }
        }

        string? yearFilter = null;
        if (!string.IsNullOrWhiteSpace(yearGroup))
        {
            if (!SecondaryFramework.IsSecondaryYearGroup(yearGroup))
            {
                throw new ArgumentException("Year group is not a KS3–KS5 year group.", nameof(yearGroup));
            }

            yearFilter = SecondaryFramework.DisplayYearGroup(yearGroup);
        }

        var cohort = pupils
            .Where(p => !p.IsDeleted && SecondaryFramework.IsSecondaryYearGroup(p.YearGroup))
            .Where(p => yearFilter is null || SecondaryFramework.DisplayYearGroup(p.YearGroup) == yearFilter)
            .OrderBy(p => SecondaryFramework.DisplayYearGroup(p.YearGroup))
            .ThenBy(p => p.Name.FamilyName)
            .ThenBy(p => p.Name.GivenName)
            .ToList();

        var subjects = subjectFilter is null
            ? ProgressSubjects.All.ToList()
            : new List<string> { subjectFilter };

        var forPoint = records
            .Where(r =>
                string.Equals(r.AcademicYear, year, StringComparison.Ordinal)
                && string.Equals(r.Checkpoint, point, StringComparison.Ordinal))
            .ToList();

        var rows = new List<ProgressPupilRow>();
        foreach (var pupil in cohort)
        {
            var keyStage = SecondaryFramework.KeyStageForYearGroup(pupil.YearGroup)!;
            var cells = subjects.Select(item =>
            {
                var match = forPoint
                    .Where(r => r.PupilId == pupil.Id && string.Equals(r.Subject, item, StringComparison.Ordinal))
                    .OrderByDescending(r => r.UpdatedAt)
                    .FirstOrDefault();
                if (match is null)
                {
                    return new ProgressCell(pupil.Id, item, null, null, null, null, false, null);
                }

                return new ProgressCell(
                    pupil.Id,
                    item,
                    match.CurrentGrade,
                    match.TargetGrade,
                    match.Effort,
                    match.Status,
                    match.NeedsIntervention,
                    match.Id);
            }).ToList();

            rows.Add(new ProgressPupilRow(
                pupil.Id,
                pupil.Name.GivenName,
                pupil.Name.FamilyName,
                SecondaryFramework.DisplayYearGroup(pupil.YearGroup),
                keyStage,
                cells,
                cells.Any(c => c.NeedsIntervention)));
        }

        return new ProgressBoard(
            year,
            point,
            yearFilter,
            subjectFilter,
            subjects,
            rows,
            rows.Count(r => r.NeedsIntervention));
    }
}
