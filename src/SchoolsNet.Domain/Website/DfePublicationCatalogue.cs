using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Website;

/// <summary>
/// Statutory online publication items from DfE guidance
/// "What maintained schools must publish online".
/// A null phase list applies to every school phase.
/// </summary>
public static class DfePublicationCatalogue
{
    public const string ContactDetails = "contact-details";
    public const string Admissions = "admissions";
    public const string Ofsted = "ofsted";
    public const string Results = "exam-assessment-results";
    public const string PerformanceTables = "performance-tables";
    public const string Curriculum = "curriculum";
    public const string BehaviourPolicy = "behaviour-policy";
    public const string Complaints = "complaints";
    public const string PupilPremium = "pupil-premium";
    public const string PeSportPremium = "pe-sport-premium";
    public const string Send = "send";
    public const string Careers = "careers";
    public const string Equality = "equality";
    public const string Governors = "governors";
    public const string Charging = "charging-remissions";
    public const string ValuesEthos = "values-ethos";
    public const string Financial = "financial-information";
    public const string PaperCopies = "paper-copies";

    private static readonly SchoolPhase[] PrimaryPhases = [SchoolPhase.Primary, SchoolPhase.AllThrough];
    private static readonly SchoolPhase[] SecondaryPhases = [SchoolPhase.Secondary, SchoolPhase.AllThrough];

    public static readonly IReadOnlyList<DfeRequirement> All =
    [
        new(ContactDetails, "Contact details"),
        new(Admissions, "Admission arrangements"),
        new(Ofsted, "Ofsted reports"),
        new(Results, "Exam and assessment results"),
        new(PerformanceTables, "Performance tables"),
        new(Curriculum, "Curriculum"),
        new(BehaviourPolicy, "Behaviour policy"),
        new(Complaints, "Complaints procedure"),
        new(PupilPremium, "Pupil premium"),
        new(PeSportPremium, "PE and sport premium", PrimaryPhases),
        new(Send, "SEND information"),
        new(Careers, "Careers programme", SecondaryPhases),
        new(Equality, "Equality objectives"),
        new(Governors, "Governors' information"),
        new(Charging, "Charging and remissions"),
        new(ValuesEthos, "Values and ethos"),
        new(Financial, "Financial information"),
        new(PaperCopies, "Paper copies")
    ];

    public static IReadOnlyList<DfeRequirement> For(SchoolPhase phase) =>
        All.Where(item => item.AppliesTo(phase)).ToList();

    public static bool Applies(string requirementId, SchoolPhase phase) =>
        All.Any(item => item.Id == Normalise(requirementId) && item.AppliesTo(phase));

    public static DfeRequirement Get(string requirementId)
    {
        var id = Normalise(requirementId);
        return All.FirstOrDefault(item => item.Id == id)
            ?? throw new ArgumentException("Statutory publication item is not recognised.", nameof(requirementId));
    }

    public static string Normalise(string requirementId)
    {
        if (string.IsNullOrWhiteSpace(requirementId))
        {
            throw new ArgumentException("Statutory publication item is required.", nameof(requirementId));
        }

        return requirementId.Trim().ToLowerInvariant();
    }
}

public sealed record DfeRequirement(string Id, string Title, SchoolPhase[]? Phases = null)
{
    public bool AppliesTo(SchoolPhase phase) => Phases is null || Phases.Contains(phase);
}
