using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Events;

public sealed class EventAssignment : Entity
{
    public Guid EventId { get; private set; }
    public Guid PupilId { get; private set; }
    public string ConsentStatus { get; private set; } = EventConsentStatuses.Pending;
    public string AttendanceStatus { get; private set; } = EventAttendanceStatuses.Unknown;
    public DateTimeOffset AssignedAt { get; private set; }

    private EventAssignment()
    {
    }

    private EventAssignment(Guid id, Guid eventId, Guid pupilId) : base(id)
    {
        EventId = eventId;
        PupilId = pupilId;
        ConsentStatus = EventConsentStatuses.Pending;
        AttendanceStatus = EventAttendanceStatuses.Unknown;
        AssignedAt = DateTimeOffset.UtcNow;
    }

    public static EventAssignment Create(Guid eventId, Guid pupilId)
    {
        if (eventId == Guid.Empty)
        {
            throw new ArgumentException("Event id is required.", nameof(eventId));
        }

        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        return new EventAssignment(Guid.CreateVersion7(), eventId, pupilId);
    }

    public void RecordConsent(string consentStatus)
    {
        var normalised = EventConsentStatuses.Normalise(consentStatus);
        if (!EventConsentStatuses.IsRecordable(normalised))
        {
            throw new ArgumentException("Consent status is not recognised.", nameof(consentStatus));
        }

        ConsentStatus = normalised;
    }

    public void RecordAttendance(string attendanceStatus)
    {
        var normalised = EventAttendanceStatuses.Normalise(attendanceStatus);
        if (!EventAttendanceStatuses.IsRecordable(normalised))
        {
            throw new ArgumentException("Attendance status is not recognised.", nameof(attendanceStatus));
        }

        AttendanceStatus = normalised;
    }
}

public static class SchoolEventTypes
{
    public const string Club = "club";
    public const string Trip = "trip";
    public const string ParentsEvening = "parents_evening";

    public static readonly IReadOnlyList<string> All = [Club, Trip, ParentsEvening];

    public static bool IsValid(string eventType) =>
        All.Contains(Normalise(eventType), StringComparer.Ordinal);

    public static string Normalise(string eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            throw new ArgumentException("Event type is required.", nameof(eventType));
        }

        return eventType.Trim().ToLowerInvariant().Replace(" ", "_").Replace("-", "_") switch
        {
            "parents" or "parent_evening" or "parents_evenings" => ParentsEvening,
            var value => value
        };
    }
}

public static class SchoolEventStatuses
{
    public const string Scheduled = "scheduled";
    public const string Cancelled = "cancelled";
    public const string Completed = "completed";
}

public static class EventConsentStatuses
{
    public const string Pending = "pending";
    public const string Granted = "granted";
    public const string Declined = "declined";

    public static bool IsRecordable(string status) =>
        status is Granted or Declined;

    public static string Normalise(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            throw new ArgumentException("Consent status is required.", nameof(status));
        }

        return status.Trim().ToLowerInvariant() switch
        {
            "yes" or "given" or "consent" => Granted,
            "no" or "refused" => Declined,
            var value => value
        };
    }
}

public static class EventAttendanceStatuses
{
    public const string Unknown = "unknown";
    public const string Present = "present";
    public const string Absent = "absent";

    public static bool IsRecordable(string status) =>
        status is Present or Absent;

    public static string Normalise(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            throw new ArgumentException("Attendance status is required.", nameof(status));
        }

        return status.Trim().ToLowerInvariant() switch
        {
            "/" or "attended" or "here" => Present,
            "n" or "no" or "away" => Absent,
            var value => value
        };
    }
}
