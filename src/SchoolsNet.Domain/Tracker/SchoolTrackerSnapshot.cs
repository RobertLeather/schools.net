namespace SchoolsNet.Domain.Tracker;

/// <summary>ROLE-04: MAT-safe Tracker aggregate for one school. Counts only.</summary>
public sealed record SchoolTrackerSnapshot(
    Guid TenantId,
    string Slug,
    string Name,
    int PrimaryPupilCount,
    int GapPupilCount,
    int JudgementCount);
