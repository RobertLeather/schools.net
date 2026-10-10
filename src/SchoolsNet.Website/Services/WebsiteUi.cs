using SchoolsNet.Domain.Website;

namespace SchoolsNet.Website.Services;

public static class WebsiteUi
{
    public static string RequirementKey(string requirementId) => requirementId switch
    {
        DfePublicationCatalogue.ContactDetails => "DfeContactDetails",
        DfePublicationCatalogue.Admissions => "DfeAdmissions",
        DfePublicationCatalogue.Ofsted => "DfeOfsted",
        DfePublicationCatalogue.Results => "DfeResults",
        DfePublicationCatalogue.PerformanceTables => "DfePerformanceTables",
        DfePublicationCatalogue.Curriculum => "DfeCurriculum",
        DfePublicationCatalogue.BehaviourPolicy => "DfeBehaviourPolicy",
        DfePublicationCatalogue.Complaints => "DfeComplaints",
        DfePublicationCatalogue.PupilPremium => "DfePupilPremium",
        DfePublicationCatalogue.PeSportPremium => "DfePeSportPremium",
        DfePublicationCatalogue.Send => "DfeSend",
        DfePublicationCatalogue.Careers => "DfeCareers",
        DfePublicationCatalogue.Equality => "DfeEquality",
        DfePublicationCatalogue.Governors => "DfeGovernors",
        DfePublicationCatalogue.Charging => "DfeCharging",
        DfePublicationCatalogue.ValuesEthos => "DfeValuesEthos",
        DfePublicationCatalogue.Financial => "DfeFinancial",
        DfePublicationCatalogue.PaperCopies => "DfePaperCopies",
        _ => "DfeContactDetails"
    };

    public static string TemplateKey(string template) => template switch
    {
        WebsiteTemplates.Split50 => "WebsiteTemplate5050",
        WebsiteTemplates.Split25_75 => "WebsiteTemplate2575",
        WebsiteTemplates.Split75_25 => "WebsiteTemplate7525",
        WebsiteTemplates.Newspaper => "WebsiteTemplateNewspaper",
        _ => "WebsiteTemplateSingle"
    };

    public static string ToolKey(string type) => type switch
    {
        WebsiteBlockTypes.Image => "WebsiteToolImage",
        WebsiteBlockTypes.Table => "WebsiteToolTable",
        WebsiteBlockTypes.Calendar => "WebsiteToolCalendar",
        WebsiteBlockTypes.Event => "WebsiteToolEvent",
        WebsiteBlockTypes.PageLink => "WebsiteToolPageLink",
        WebsiteBlockTypes.HorizontalRule => "WebsiteToolRule",
        WebsiteBlockTypes.ParentNotice => "WebsiteToolNotice",
        _ => "WebsiteToolText"
    };
}
