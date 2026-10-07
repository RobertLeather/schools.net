using Microsoft.Extensions.DependencyInjection;
using SchoolsNet.Application.Auth;
using SchoolsNet.Application.People;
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

        return services;
    }
}
