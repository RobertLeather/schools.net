using System.Xml.Linq;
using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Assessments;

public static class AssessmentArtefactBuilder
{
    public static string Build(
        AssessmentSubmission submission,
        IReadOnlyList<StatutoryAssessmentResult> results,
        IReadOnlyDictionary<Guid, Pupil> pupils,
        string schoolName)
    {
        ArgumentNullException.ThrowIfNull(submission);
        ArgumentNullException.ThrowIfNull(results);
        ArgumentNullException.ThrowIfNull(pupils);

        var byId = results.ToDictionary(r => r.Id);
        var rows = new XElement("Results");
        foreach (var item in submission.Items)
        {
            if (!byId.TryGetValue(item.ResultId, out var result))
            {
                continue;
            }

            pupils.TryGetValue(result.PupilId, out var pupil);
            rows.Add(new XElement(
                "Result",
                new XElement("PupilId", result.PupilId),
                new XElement("UPN", pupil?.Upn ?? string.Empty),
                new XElement("GivenName", pupil?.Name.GivenName ?? string.Empty),
                new XElement("FamilyName", pupil?.Name.FamilyName ?? string.Empty),
                new XElement("AssessmentType", result.AssessmentType),
                new XElement("Subject", result.Subject),
                new XElement("AcademicYear", result.AcademicYear),
                new XElement("Outcome", result.Result),
                new XElement("ResultDate", result.ResultDate.ToString("yyyy-MM-dd"))));
        }

        var doc = new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(
                "StatutoryAssessmentSubmission",
                new XElement("Header",
                    new XElement("SupplierID", "schools.net"),
                    new XElement("SchoolName", schoolName),
                    new XElement("AssessmentType", submission.AssessmentType),
                    new XElement("AcademicYear", submission.AcademicYear),
                    new XElement("GeneratedAt", DateTimeOffset.UtcNow.ToString("O"))),
                rows));

        return doc.ToString();
    }
}
