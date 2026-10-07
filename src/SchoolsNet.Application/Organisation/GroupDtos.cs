namespace SchoolsNet.Application.Organisation;

public sealed record TeachingGroupDto(
    Guid Id,
    string Name,
    string Code,
    string? YearGroup,
    string GroupType,
    int MemberCount);

public sealed record TeachingGroupDetailDto(
    Guid Id,
    string Name,
    string Code,
    string? YearGroup,
    string GroupType,
    IReadOnlyList<GroupMemberDto> Members);

public sealed record GroupMemberDto(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? YearGroup,
    string? RegistrationGroup);
