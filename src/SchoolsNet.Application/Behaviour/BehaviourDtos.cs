namespace SchoolsNet.Application.Behaviour;

public sealed record InvolvementDto(Guid PupilId, string GivenName, string FamilyName, string Role);

public sealed record BehaviourOutcomeDto(
    Guid Id,
    string Action,
    string? Sanction,
    string? Notes,
    Guid RecordedByUserId,
    DateTimeOffset RecordedAt);

public sealed record BehaviourIncidentDto(
    Guid Id,
    DateTimeOffset OccurredAt,
    string Location,
    string Category,
    string Description,
    string Status,
    Guid RecordedByUserId,
    Guid? LinkedSafeguardingConcernId,
    IReadOnlyList<InvolvementDto> Involvements,
    IReadOnlyList<BehaviourOutcomeDto> Outcomes,
    string? SendFlags,
    IReadOnlyList<string> SendPlanSummaries);

public sealed record BehaviourIncidentSummaryDto(
    Guid Id,
    DateTimeOffset OccurredAt,
    string Location,
    string Category,
    string Status,
    IReadOnlyList<string> PupilNames);

public sealed record PupilBehaviourTimelineDto(
    Guid PupilId,
    string? SendFlags,
    IReadOnlyList<BehaviourIncidentDto> Incidents);
