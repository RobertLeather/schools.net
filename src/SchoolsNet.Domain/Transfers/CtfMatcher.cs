using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Transfers;

/// <summary>XFR-02: match incoming CTF pupils to existing records.</summary>
public static class CtfMatcher
{
    public static Pupil? FindExisting(CtfPupilRecord incoming, IReadOnlyList<Pupil> pupils)
    {
        ArgumentNullException.ThrowIfNull(incoming);
        ArgumentNullException.ThrowIfNull(pupils);

        if (!string.IsNullOrWhiteSpace(incoming.Upn))
        {
            var byUpn = pupils.FirstOrDefault(p =>
                string.Equals(p.Upn, incoming.Upn, StringComparison.OrdinalIgnoreCase));
            if (byUpn is not null)
            {
                return byUpn;
            }
        }

        return pupils.FirstOrDefault(p =>
            string.Equals(p.Name.GivenName, incoming.GivenName, StringComparison.OrdinalIgnoreCase)
            && string.Equals(p.Name.FamilyName, incoming.FamilyName, StringComparison.OrdinalIgnoreCase)
            && p.DateOfBirth == incoming.DateOfBirth);
    }

    public static bool HasIdentityConflict(Pupil existing, CtfPupilRecord incoming)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(incoming);

        var nameDiffers =
            !string.Equals(existing.Name.GivenName, incoming.GivenName, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(existing.Name.FamilyName, incoming.FamilyName, StringComparison.OrdinalIgnoreCase);
        var dobDiffers = incoming.DateOfBirth is not null && existing.DateOfBirth != incoming.DateOfBirth;
        return nameDiffers || dobDiffers;
    }
}
