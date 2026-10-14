using SchoolsNet.Domain.People;

namespace SchoolsNet.Application.People;

internal static class PupilMapper
{
    public static PupilDto ToDto(Pupil pupil) =>
        new(
            pupil.Id,
            pupil.Name.GivenName,
            pupil.Name.FamilyName,
            pupil.Name.PreferredName,
            pupil.DateOfBirth,
            pupil.Upn,
            pupil.YearId,
            pupil.YearGroup,
            pupil.RegistrationGroup,
            pupil.Status,
            pupil.SendFlags,
            pupil.SafeguardingNotes);

    public static PupilDto ToFilteredDto(Pupil pupil, IEnumerable<string> roles) =>
        Records.RoleFieldFilter.FilterPupil(ToDto(pupil), roles);

    public static ContactDto ToDto(Contact contact) =>
        new(
            contact.Id,
            contact.Name.GivenName,
            contact.Name.FamilyName,
            contact.Name.PreferredName,
            contact.Email,
            contact.Phone);

    public static PupilContactLinkDto ToDto(PupilContactLink link) =>
        new(
            link.Id,
            link.PupilId,
            link.ContactId,
            link.Relationship,
            link.Priority,
            link.HasParentalResponsibility);

    public static StaffDto ToDto(StaffMember staff) =>
        new(
            staff.Id,
            staff.Name.GivenName,
            staff.Name.FamilyName,
            staff.Name.PreferredName,
            staff.Email,
            staff.StaffCode,
            staff.StartDate,
            staff.EmploymentStatus,
            staff.UserAccountId);
}
