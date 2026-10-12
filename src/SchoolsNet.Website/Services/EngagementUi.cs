namespace SchoolsNet.Website.Services;

/// <summary>COM-01 / EVT-01 / OBS-01 / MAT-01: localisation keys for engagement screens.</summary>
public static class EngagementUi
{
    public static string ChannelKey(string? channel) => channel?.ToLowerInvariant() switch
    {
        "email" => "ChannelEmail",
        "sms" => "ChannelSms",
        _ => "Channel"
    };

    public static string AudienceTypeKey(string? audienceType) => audienceType?.ToLowerInvariant() switch
    {
        "year" => "AudienceYear",
        "class" => "AudienceClass",
        "cohort" => "AudienceCohort",
        "custom" => "AudienceCustom",
        _ => "AudienceType"
    };

    public static string MessageStatusKey(string? status) => status?.ToLowerInvariant() switch
    {
        "draft" => "MessageDraft",
        "queued" => "MessageQueued",
        "sent" => "MessageSent",
        "failed" => "MessageFailed",
        "pending" => "RecipientPending",
        "skipped" => "RecipientSkipped",
        _ => "Status"
    };

    public static string EventTypeKey(string? eventType) => eventType?.ToLowerInvariant() switch
    {
        "club" => "EventTypeClub",
        "trip" => "EventTypeTrip",
        "parents_evening" => "EventTypeParentsEvening",
        _ => "EventType"
    };

    public static string EventStatusKey(string? status) => status?.ToLowerInvariant() switch
    {
        "scheduled" => "EventStatusScheduled",
        "cancelled" => "EventStatusCancelled",
        "completed" => "EventStatusCompleted",
        _ => "Status"
    };

    public static string ConsentKey(string? status) => status?.ToLowerInvariant() switch
    {
        "pending" => "ConsentPending",
        "granted" => "ConsentGranted",
        "declined" => "ConsentDeclined",
        _ => "Consent"
    };

    public static string EventAttendanceKey(string? status) => status?.ToLowerInvariant() switch
    {
        "unknown" => "EventAttendanceUnknown",
        "present" => "EventAttendancePresent",
        "absent" => "EventAttendanceAbsent",
        _ => "Attendance"
    };

    public static string JudgementKey(string? judgement) => judgement?.ToLowerInvariant() switch
    {
        "outstanding" => "ObserveOutstanding",
        "good" => "ObserveGood",
        "requires_improvement" => "ObserveRequiresImprovement",
        "inadequate" => "ObserveInadequate",
        _ => "ObserveJudgement"
    };

    public static string PriorityStatusKey(string? status) => status?.ToLowerInvariant() switch
    {
        "open" => "PriorityOpen",
        "closed" => "PriorityClosed",
        _ => "Status"
    };
}
