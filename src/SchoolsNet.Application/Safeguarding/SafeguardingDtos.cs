using SchoolsNet.Application.Attendance;
using SchoolsNet.Application.Behaviour;

namespace SchoolsNet.Application.Safeguarding;

public sealed record SendPlanDto(
    Guid Id,
    Guid PupilId,
    string PlanType,
    string Summary,
    string Status,
    DateOnly? ReviewDate);

public sealed record SafeguardingConcernDto(
    Guid Id,
    Guid PupilId,
    DateTimeOffset OccurredAt,
    string Category,
    string Notes,
    string Status,
    Guid RecordedByUserId,
    Guid? LinkedIncidentId);

public sealed record SafeguardingContextDto(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? SendFlags,
    IReadOnlyList<SendPlanDto> SendPlans,
    IReadOnlyList<SafeguardingConcernDto> Concerns,
    PupilAttendanceFeedDto Attendance,
    IReadOnlyList<BehaviourIncidentSummaryDto> RecentIncidents);
