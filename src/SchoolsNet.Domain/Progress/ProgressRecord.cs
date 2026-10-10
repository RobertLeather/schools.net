using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Progress;

/// <summary>SECND-02: one pupil × subject × checkpoint grade in Pupil Progress.</summary>
public sealed class ProgressRecord : AggregateRoot
{
    public Guid PupilId { get; private set; }
    public string Subject { get; private set; } = null!;
    public string AcademicYear { get; private set; } = null!;
    public string Checkpoint { get; private set; } = null!;
    public string KeyStage { get; private set; } = null!;
    public string YearGroup { get; private set; } = null!;
    public string CurrentGrade { get; private set; } = null!;
    public string TargetGrade { get; private set; } = null!;
    public string Effort { get; private set; } = null!;
    public Guid RecordedByUserId { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public string Status => ProgressStatuses.Compare(KeyStage, CurrentGrade, TargetGrade);

    public bool NeedsIntervention => ProgressStatuses.NeedsIntervention(Status);

    private ProgressRecord()
    {
    }

    private ProgressRecord(
        Guid id,
        Guid pupilId,
        string subject,
        string academicYear,
        string checkpoint,
        string keyStage,
        string yearGroup,
        string currentGrade,
        string targetGrade,
        string effort,
        Guid recordedByUserId) : base(id)
    {
        PupilId = pupilId;
        Subject = subject;
        AcademicYear = academicYear;
        Checkpoint = checkpoint;
        KeyStage = keyStage;
        YearGroup = yearGroup;
        CurrentGrade = currentGrade;
        TargetGrade = targetGrade;
        Effort = effort;
        RecordedByUserId = recordedByUserId;
        var now = DateTimeOffset.UtcNow;
        RecordedAt = now;
        UpdatedAt = now;
    }

    public static ProgressRecord Record(
        Guid pupilId,
        string subject,
        string academicYear,
        string checkpoint,
        string keyStage,
        string yearGroup,
        string currentGrade,
        string targetGrade,
        string effort,
        Guid recordedByUserId)
    {
        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        if (string.IsNullOrWhiteSpace(academicYear))
        {
            throw new ArgumentException("Academic year is required.", nameof(academicYear));
        }

        var normalisedSubject = ProgressSubjects.Normalise(subject);
        if (!ProgressSubjects.IsValid(normalisedSubject))
        {
            throw new ArgumentException("Subject is not recognised.", nameof(subject));
        }

        var normalisedCheckpoint = ProgressCheckpoints.Normalise(checkpoint);
        if (!ProgressCheckpoints.IsValid(normalisedCheckpoint))
        {
            throw new ArgumentException("Checkpoint is not recognised.", nameof(checkpoint));
        }

        var normalisedKeyStage = SecondaryKeyStages.Normalise(keyStage);
        if (!SecondaryKeyStages.IsValid(normalisedKeyStage))
        {
            throw new ArgumentException("Key stage is not recognised.", nameof(keyStage));
        }

        var pupilKeyStage = SecondaryFramework.KeyStageForYearGroup(yearGroup);
        if (pupilKeyStage is null || !string.Equals(pupilKeyStage, normalisedKeyStage, StringComparison.Ordinal))
        {
            throw new ArgumentException("Year group does not belong to the key stage.", nameof(yearGroup));
        }

        if (!ProgressGrades.IsValid(normalisedKeyStage, currentGrade))
        {
            throw new ArgumentException("Current grade is not valid for the key stage.", nameof(currentGrade));
        }

        if (!ProgressGrades.IsValid(normalisedKeyStage, targetGrade))
        {
            throw new ArgumentException("Target grade is not valid for the key stage.", nameof(targetGrade));
        }

        var normalisedEffort = ProgressEfforts.Normalise(effort);
        if (!ProgressEfforts.IsValid(normalisedEffort))
        {
            throw new ArgumentException("Effort is not recognised.", nameof(effort));
        }

        var record = new ProgressRecord(
            Guid.CreateVersion7(),
            pupilId,
            normalisedSubject,
            academicYear.Trim(),
            normalisedCheckpoint,
            normalisedKeyStage,
            SecondaryFramework.DisplayYearGroup(yearGroup),
            ProgressGrades.Normalise(currentGrade),
            ProgressGrades.Normalise(targetGrade),
            normalisedEffort,
            recordedByUserId);

        record.Raise(new ProgressRecorded(
            record.Id,
            pupilId,
            record.Subject,
            record.AcademicYear,
            record.Checkpoint,
            record.Status));
        return record;
    }

    public void UpdateGrades(string currentGrade, string targetGrade, string effort, Guid recordedByUserId)
    {
        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        if (!ProgressGrades.IsValid(KeyStage, currentGrade))
        {
            throw new ArgumentException("Current grade is not valid for the key stage.", nameof(currentGrade));
        }

        if (!ProgressGrades.IsValid(KeyStage, targetGrade))
        {
            throw new ArgumentException("Target grade is not valid for the key stage.", nameof(targetGrade));
        }

        var normalisedEffort = ProgressEfforts.Normalise(effort);
        if (!ProgressEfforts.IsValid(normalisedEffort))
        {
            throw new ArgumentException("Effort is not recognised.", nameof(effort));
        }

        CurrentGrade = ProgressGrades.Normalise(currentGrade);
        TargetGrade = ProgressGrades.Normalise(targetGrade);
        Effort = normalisedEffort;
        RecordedByUserId = recordedByUserId;
        UpdatedAt = DateTimeOffset.UtcNow;
        Raise(new ProgressRecordUpdated(Id, PupilId, Subject, CurrentGrade, TargetGrade, Status));
    }
}

public sealed record ProgressRecorded(
    Guid ProgressRecordId,
    Guid PupilId,
    string Subject,
    string AcademicYear,
    string Checkpoint,
    string Status) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record ProgressRecordUpdated(
    Guid ProgressRecordId,
    Guid PupilId,
    string Subject,
    string CurrentGrade,
    string TargetGrade,
    string Status) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
