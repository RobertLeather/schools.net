using Microsoft.Extensions.DependencyInjection;
using SchoolsNet.Application.Analytics;
using SchoolsNet.Application.Assessments;
using SchoolsNet.Application.Attendance;
using SchoolsNet.Application.Auth;
using SchoolsNet.Application.Behaviour;
using SchoolsNet.Application.Communicate;
using SchoolsNet.Application.Events;
using SchoolsNet.Application.Exams;
using SchoolsNet.Application.Mat;
using SchoolsNet.Application.Observe;
using SchoolsNet.Application.Meals;
using SchoolsNet.Application.Modules;
using SchoolsNet.Application.Organisation;
using SchoolsNet.Application.People;
using SchoolsNet.Application.Progress;
using SchoolsNet.Application.Reporting;
using SchoolsNet.Application.Safeguarding;
using SchoolsNet.Application.Statutory;
using SchoolsNet.Application.Tenancy;
using SchoolsNet.Application.Tracker;
using SchoolsNet.Application.Transfers;

namespace SchoolsNet.Application.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ProvisionTenantHandler>();
        services.AddScoped<GetTenantBySlugHandler>();
        services.AddScoped<UpdateTenantCountryHandler>();
        services.AddScoped<UpdateTenantDefaultLanguageHandler>();
        services.AddScoped<CreateCountryHandler>();
        services.AddScoped<ListCountriesHandler>();
        services.AddScoped<GetCountryHandler>();
        services.AddScoped<UpdateCountryHandler>();
        services.AddScoped<DeleteCountryHandler>();
        services.AddScoped<CreateLanguageHandler>();
        services.AddScoped<ListLanguagesHandler>();
        services.AddScoped<GetLanguageHandler>();
        services.AddScoped<UpdateLanguageHandler>();
        services.AddScoped<DeleteLanguageHandler>();
        services.AddScoped<CreateYearHandler>();
        services.AddScoped<ListYearsHandler>();
        services.AddScoped<GetYearHandler>();
        services.AddScoped<UpdateYearHandler>();
        services.AddScoped<DeleteYearHandler>();

        services.AddScoped<LoginHandler>();
        services.AddScoped<LogoutHandler>();
        services.AddScoped<GetMeHandler>();
        services.AddScoped<UpdatePreferredThemeHandler>();
        services.AddScoped<CreateInviteHandler>();
        services.AddScoped<AcceptInviteHandler>();
        services.AddScoped<StartOidcLoginHandler>();
        services.AddScoped<CompleteOidcLoginHandler>();
        services.AddScoped<ListOidcProvidersHandler>();

        services.AddScoped<CreatePupilHandler>();
        services.AddScoped<UpdatePupilHandler>();
        services.AddScoped<ListPupilsHandler>();
        services.AddScoped<GetPupilHandler>();
        services.AddScoped<CreateContactHandler>();
        services.AddScoped<GetContactHandler>();
        services.AddScoped<ListContactsHandler>();
        services.AddScoped<ListPupilContactsHandler>();
        services.AddScoped<LinkContactToPupilHandler>();
        services.AddScoped<CreateStaffHandler>();
        services.AddScoped<ListStaffHandler>();
        services.AddScoped<GetStaffHandler>();
        services.AddScoped<UpdateStaffHandler>();
        services.AddScoped<LinkStaffUserHandler>();
        services.AddScoped<UpdateTenantDefaultLanguageHandler>();

        services.AddScoped<ListTeachingGroupsHandler>();
        services.AddScoped<GetTeachingGroupHandler>();
        services.AddScoped<CreateTeachingGroupHandler>();
        services.AddScoped<AddGroupMemberHandler>();

        services.AddScoped<ListAttendanceCodesHandler>();
        services.AddScoped<ListRegistersHandler>();
        services.AddScoped<OpenRegisterHandler>();
        services.AddScoped<GetRegisterHandler>();
        services.AddScoped<SaveRegisterHandler>();
        services.AddScoped<ReopenRegisterHandler>();
        services.AddScoped<AmendAttendanceMarkHandler>();
        services.AddScoped<GetAttendanceTrendsHandler>();
        services.AddScoped<GetInterventionsHandler>();
        services.AddScoped<GetPupilAttendanceHandler>();

        services.AddScoped<LogIncidentHandler>();
        services.AddScoped<GetIncidentHandler>();
        services.AddScoped<ListIncidentsHandler>();
        services.AddScoped<UpdateIncidentHandler>();
        services.AddScoped<RecordOutcomeHandler>();
        services.AddScoped<GetPupilBehaviourTimelineHandler>();

        services.AddScoped<CreateSendPlanHandler>();
        services.AddScoped<ListSendPlansHandler>();
        services.AddScoped<RecordSafeguardingConcernHandler>();
        services.AddScoped<ListSafeguardingConcernsHandler>();
        services.AddScoped<GetSafeguardingContextHandler>();

        services.AddScoped<ListMealChoicesHandler>();
        services.AddScoped<ListMealEligibilityHandler>();
        services.AddScoped<UpsertMealEligibilityHandler>();
        services.AddScoped<ListMealRegistersHandler>();
        services.AddScoped<OpenMealRegisterHandler>();
        services.AddScoped<GetMealRegisterHandler>();
        services.AddScoped<SaveMealRegisterHandler>();
        services.AddScoped<GetMealReportHandler>();

        services.AddScoped<ListCensusReturnsHandler>();
        services.AddScoped<CreateCensusReturnHandler>();
        services.AddScoped<GetCensusReturnHandler>();
        services.AddScoped<CollectCensusHandler>();
        services.AddScoped<ValidateCensusHandler>();
        services.AddScoped<OverrideCensusFieldHandler>();
        services.AddScoped<SubmitCensusHandler>();

        services.AddScoped<ListStatutoryAssessmentsHandler>();
        services.AddScoped<RecordStatutoryAssessmentHandler>();
        services.AddScoped<ListAssessmentSubmissionsHandler>();
        services.AddScoped<CreateAssessmentSubmissionHandler>();
        services.AddScoped<GetAssessmentSubmissionHandler>();
        services.AddScoped<SubmitAssessmentHandler>();

        services.AddScoped<ExportCtfHandler>();
        services.AddScoped<ListCtfExportsHandler>();
        services.AddScoped<GetCtfExportHandler>();
        services.AddScoped<ImportCtfHandler>();
        services.AddScoped<ListCtfImportsHandler>();
        services.AddScoped<GetCtfImportHandler>();
        services.AddScoped<ResolveCtfConflictHandler>();
        services.AddScoped<SendS2SHandler>();
        services.AddScoped<ListS2STransfersHandler>();

        services.AddScoped<ListReportsHandler>();
        services.AddScoped<ListRecentReportRunsHandler>();
        services.AddScoped<RunReportHandler>();
        services.AddScoped<ExportReportHandler>();

        services.AddScoped<ListTrackerClassesHandler>();
        services.AddScoped<GetTrackerClassHandler>();
        services.AddScoped<GetTrackerGapsHandler>();
        services.AddScoped<RecordFormativeJudgementHandler>();
        services.AddScoped<IngestMisAssessmentsHandler>();
        services.AddScoped<GetRoleHomeHandler>();

        services.AddScoped<ListModulesHandler>();
        services.AddScoped<GetProgressBoardHandler>();
        services.AddScoped<RecordProgressHandler>();
        services.AddScoped<GetAnalyticsHandler>();
        services.AddScoped<ListInterventionsHandler>();
        services.AddScoped<OpenInterventionHandler>();
        services.AddScoped<CloseInterventionHandler>();
        services.AddScoped<ListSefEvidenceHandler>();
        services.AddScoped<RecordSefEvidenceHandler>();
        services.AddScoped<ListExamEntriesHandler>();
        services.AddScoped<EnterExamHandler>();
        services.AddScoped<RecordExamResultHandler>();
        services.AddScoped<WithdrawExamHandler>();

        services.AddScoped<ListCommunicationAudiencesHandler>();
        services.AddScoped<PreviewAudienceHandler>();
        services.AddScoped<ListCommunicationMessagesHandler>();
        services.AddScoped<SendCommunicationHandler>();
        services.AddScoped<ListCustomListsHandler>();
        services.AddScoped<CreateCustomListHandler>();

        services.AddScoped<ListSchoolEventsHandler>();
        services.AddScoped<CreateSchoolEventHandler>();
        services.AddScoped<AssignEventPupilsHandler>();
        services.AddScoped<RecordEventConsentHandler>();
        services.AddScoped<RecordEventAttendanceHandler>();
        services.AddScoped<CancelSchoolEventHandler>();

        services.AddScoped<ListImprovementPrioritiesHandler>();
        services.AddScoped<OpenImprovementPriorityHandler>();
        services.AddScoped<ListLessonObservationsHandler>();
        services.AddScoped<RecordLessonObservationHandler>();

        services.AddScoped<GetMatDashboardHandler>();

        return services;
    }
}
