using SchoolsNet.Domain.Common;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Domain.Analytics;

/// <summary>SECND-01: an open or closed intervention against a pupil and subject.</summary>
public sealed class AnalyticsIntervention : AggregateRoot
{
    public Guid PupilId { get; private set; }
    public string Subject { get; private set; } = null!;
    public string AcademicYear { get; private set; } = null!;
    public string KeyStage { get; private set; } = null!;
    public string Reason { get; private set; } = null!;
    public string Action { get; private set; } = null!;
    public string Status { get; private set; } = null!;
    public Guid OpenedByUserId { get; private set; }
    public DateTimeOffset OpenedAt { get; private set; }
    public Guid? ClosedByUserId { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    public bool IsOpen => Status == InterventionStatuses.Open;

    private AnalyticsIntervention()
    {
    }

    private AnalyticsIntervention(
        Guid id,
        Guid pupilId,
        string subject,
        string academicYear,
        string keyStage,
        string reason,
        string action,
        Guid openedByUserId) : base(id)
    {
        PupilId = pupilId;
        Subject = subject;
        AcademicYear = academicYear;
        KeyStage = keyStage;
        Reason = reason;
        Action = action;
        Status = InterventionStatuses.Open;
        OpenedByUserId = openedByUserId;
        OpenedAt = DateTimeOffset.UtcNow;
    }

    public static AnalyticsIntervention Open(
        Guid pupilId,
        string subject,
        string academicYear,
        string keyStage,
        string reason,
        string action,
        Guid openedByUserId)
    {
        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (openedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Opened-by user id is required.", nameof(openedByUserId));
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

        var normalisedKeyStage = SecondaryKeyStages.Normalise(keyStage);
        if (!SecondaryKeyStages.IsValid(normalisedKeyStage))
        {
            throw new ArgumentException("Key stage is not recognised.", nameof(keyStage));
        }

        var normalisedReason = RequireText(reason, 500, "Reason", nameof(reason));
        var normalisedAction = RequireText(action, 1000, "Action", nameof(action));

        var intervention = new AnalyticsIntervention(
            Guid.CreateVersion7(),
            pupilId,
            normalisedSubject,
            academicYear.Trim(),
            normalisedKeyStage,
            normalisedReason,
            normalisedAction,
            openedByUserId);
        intervention.Raise(new InterventionOpened(intervention.Id, pupilId, intervention.Subject, intervention.AcademicYear));
        return intervention;
    }

    public void Close(Guid closedByUserId)
    {
        if (closedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Closed-by user id is required.", nameof(closedByUserId));
        }

        if (!IsOpen)
        {
            throw new InvalidOperationException("Intervention is already closed.");
        }

        Status = InterventionStatuses.Closed;
        ClosedByUserId = closedByUserId;
        ClosedAt = DateTimeOffset.UtcNow;
        Raise(new InterventionClosed(Id, PupilId, Subject));
    }

    private static string RequireText(string value, int maxLength, string label, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{label} is required.", paramName);
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{label} must be {maxLength} characters or fewer.", paramName);
        }

        return trimmed;
    }
}

public static class InterventionStatuses
{
    public const string Open = "open";
    public const string Closed = "closed";
}

public sealed record InterventionOpened(Guid InterventionId, Guid PupilId, string Subject, string AcademicYear) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record InterventionClosed(Guid InterventionId, Guid PupilId, string Subject) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
