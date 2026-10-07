using Microsoft.Extensions.DependencyInjection;
using SchoolsNet.Application.Attendance;
using SchoolsNet.Application.Auth;
using SchoolsNet.Application.Behaviour;
using SchoolsNet.Application.Organisation;
using SchoolsNet.Application.People;
using SchoolsNet.Application.Safeguarding;
using SchoolsNet.Application.Tenancy;

namespace SchoolsNet.Application.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ProvisionTenantHandler>();
        services.AddScoped<GetTenantBySlugHandler>();

        services.AddScoped<LoginHandler>();
        services.AddScoped<LogoutHandler>();
        services.AddScoped<GetMeHandler>();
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

        return services;
    }
}
