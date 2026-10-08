using System.Xml.Linq;

namespace SchoolsNet.Domain.Statutory;

/// <summary>STAT-03 / STAT-04: submission artefact from collected MIS fields (no re-keying).</summary>
public static class CensusArtefactBuilder
{
    public static string Build(CensusReturn census, string schoolName, string? urn, string? laEstab)
    {
        ArgumentNullException.ThrowIfNull(census);
        var rootName = census.ReturnType == CensusReturnTypes.SchoolWorkforce
            ? "SchoolWorkforceCensus"
            : "SchoolCensus";

        var members = new XElement("Members");
        foreach (var member in census.Members)
        {
            var element = new XElement(
                "Member",
                new XAttribute("id", member.Id),
                new XAttribute("source", member.SourceEntityType),
                new XAttribute("sourceId", member.SourceEntityId));

            var fields = member.SourceEntityType == CensusSourceEntityTypes.Staff
                ? CensusFieldNames.StaffFields
                : CensusFieldNames.PupilFields;
            foreach (var field in fields)
            {
                var value = member.GetEffective(field, census.Overrides);
                if (value is not null)
                {
                    element.Add(new XElement(ToXmlName(field), value));
                }
            }

            members.Add(element);
        }

        var doc = new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(
                rootName,
                new XElement("Header",
                    new XElement("SupplierID", "schools.net"),
                    new XElement("AcademicYear", census.AcademicYear),
                    new XElement("CensusDate", census.CensusDate.ToString("yyyy-MM-dd")),
                    new XElement("ReturnType", census.ReturnType),
                    new XElement("SchoolName", schoolName),
                    new XElement("URN", urn ?? string.Empty),
                    new XElement("LAESTAB", laEstab ?? string.Empty),
                    new XElement("GeneratedAt", DateTimeOffset.UtcNow.ToString("O"))),
                members));

        return doc.ToString();
    }

    private static string ToXmlName(string fieldName) =>
        string.Concat(fieldName.Split('_', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
}
