using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.People;

public sealed class PersonName : ValueObject
{
    public string GivenName { get; }
    public string FamilyName { get; }
    public string? PreferredName { get; }

    private PersonName(string givenName, string familyName, string? preferredName)
    {
        GivenName = givenName;
        FamilyName = familyName;
        PreferredName = preferredName;
    }

    public static PersonName Create(string givenName, string familyName, string? preferredName = null)
    {
        if (string.IsNullOrWhiteSpace(givenName))
        {
            throw new ArgumentException("Given name is required.", nameof(givenName));
        }

        if (string.IsNullOrWhiteSpace(familyName))
        {
            throw new ArgumentException("Family name is required.", nameof(familyName));
        }

        return new PersonName(
            givenName.Trim(),
            familyName.Trim(),
            string.IsNullOrWhiteSpace(preferredName) ? null : preferredName.Trim());
    }

    public string DisplayName =>
        string.IsNullOrWhiteSpace(PreferredName) ? $"{GivenName} {FamilyName}" : PreferredName;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return GivenName;
        yield return FamilyName;
        yield return PreferredName;
    }

    public override string ToString() => DisplayName;
}
