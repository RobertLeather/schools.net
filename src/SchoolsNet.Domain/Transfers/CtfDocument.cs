using System.Globalization;
using System.Xml.Linq;
using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Transfers;

/// <summary>XFR-01 / XFR-02: Common Transfer File generate and parse (DfE-style subset).</summary>
public static class CtfDocument
{
    public const string Version = "24.0";

    public static string Generate(
        CtfSchoolHeader source,
        IReadOnlyList<CtfPupilRecord> pupils)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(pupils);

        var lea = SplitLaEstab(source.LaEstab).Lea;
        var estab = SplitLaEstab(source.LaEstab).Estab;
        var pupilData = new XElement("CTFpupilData");
        foreach (var pupil in pupils)
        {
            pupilData.Add(new XElement(
                "Pupil",
                Optional("UPN", pupil.Upn),
                new XElement("Surname", pupil.FamilyName),
                new XElement("Forename", pupil.GivenName),
                Optional("DOB", pupil.DateOfBirth?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                Optional("YearGroup", pupil.YearGroup),
                Optional("RegGroup", pupil.RegistrationGroup),
                Optional("EnrolStatus", pupil.Status),
                Optional("FSMeligible", pupil.FsmEligibility),
                Optional("SENprovision", pupil.SendProvision)));
        }

        var doc = new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(
                "CTfile",
                new XElement(
                    "Header",
                    new XElement("DocumentName", "Common Transfer File"),
                    new XElement("CTFversion", Version),
                    new XElement("DateTime", DateTimeOffset.UtcNow.ToString("O")),
                    new XElement("DocumentQualifier", "partial"),
                    new XElement("SupplierID", "schools.net"),
                    new XElement(
                        "SourceSchool",
                        new XElement("LEA", lea),
                        new XElement("Estab", estab),
                        new XElement("URN", source.Urn ?? string.Empty),
                        new XElement("SchoolName", source.SchoolName),
                        new XElement("AcademicYear", source.AcademicYear))),
                pupilData));

        return doc.ToString();
    }

    public static IReadOnlyList<CtfPupilRecord> Parse(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml))
        {
            throw new ArgumentException("CTF XML is required.", nameof(xml));
        }

        XDocument doc;
        try
        {
            doc = XDocument.Parse(xml);
        }
        catch (Exception ex)
        {
            throw new ArgumentException("CTF XML could not be parsed.", nameof(xml), ex);
        }

        var pupils = doc.Descendants("Pupil").Select(ReadPupil).ToList();
        if (pupils.Count == 0)
        {
            throw new ArgumentException("CTF contains no pupil records.", nameof(xml));
        }

        return pupils;
    }

    public static CtfPupilRecord FromPupil(
        Pupil pupil,
        string? fsmEligibility,
        string? sendProvision) =>
        new(
            pupil.Upn,
            pupil.Name.GivenName,
            pupil.Name.FamilyName,
            pupil.DateOfBirth,
            pupil.YearGroup,
            pupil.RegistrationGroup,
            pupil.Status,
            fsmEligibility,
            sendProvision);

    private static CtfPupilRecord ReadPupil(XElement element)
    {
        var given = Text(element, "Forename");
        var family = Text(element, "Surname");
        if (string.IsNullOrWhiteSpace(given) || string.IsNullOrWhiteSpace(family))
        {
            throw new ArgumentException("Each CTF pupil requires Forename and Surname.");
        }

        DateOnly? dob = null;
        var dobText = Text(element, "DOB");
        if (!string.IsNullOrWhiteSpace(dobText)
            && DateOnly.TryParse(dobText, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            dob = parsed;
        }

        return new CtfPupilRecord(
            NullIfBlank(Text(element, "UPN")),
            given,
            family,
            dob,
            NullIfBlank(Text(element, "YearGroup")),
            NullIfBlank(Text(element, "RegGroup")),
            NullIfBlank(Text(element, "EnrolStatus")),
            NullIfBlank(Text(element, "FSMeligible")),
            NullIfBlank(Text(element, "SENprovision")));
    }

    private static XElement? Optional(string name, string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : new XElement(name, value);

    private static string Text(XElement parent, string name) =>
        parent.Element(name)?.Value.Trim() ?? string.Empty;

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static (string Lea, string Estab) SplitLaEstab(string? laEstab)
    {
        if (string.IsNullOrWhiteSpace(laEstab))
        {
            return ("000", "0000");
        }

        var parts = laEstab.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length >= 2)
        {
            return (parts[0], parts[1]);
        }

        return parts[0].Length >= 7
            ? (parts[0][..3], parts[0][3..])
            : (parts[0], "0000");
    }
}
