using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Infrastructure.Context;
using SchoolsNet.Infrastructure.Health;
using SchoolsNet.Infrastructure.Oidc;
using SchoolsNet.Infrastructure.Options;
using SchoolsNet.Infrastructure.Communicate;
using SchoolsNet.Infrastructure.Persistence;
using SchoolsNet.Infrastructure.Persistence.Repositories;
using SchoolsNet.Infrastructure.Redis;
using SchoolsNet.Infrastructure.Reporting;
using SchoolsNet.Infrastructure.Security;
using SchoolsNet.Infrastructure.Seeding;
using SchoolsNet.Infrastructure.Transfers;
using StackExchange.Redis;

namespace SchoolsNet.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<SchoolsNetOptions>(options =>
        {
            configuration.GetSection(SchoolsNetOptions.SectionName).Bind(options);

            if (string.IsNullOrWhiteSpace(options.PlatformConnectionString))
            {
                options.PlatformConnectionString =
                    configuration.GetConnectionString("Platform") ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(options.RedisConnectionString))
            {
                options.RedisConnectionString =
                    configuration.GetConnectionString("Redis") ?? string.Empty;
            }
        });

        var platformCs = configuration.GetConnectionString("Platform")
            ?? configuration.GetSection(SchoolsNetOptions.SectionName)["PlatformConnectionString"]
            ?? string.Empty;

        var redisCs = configuration.GetConnectionString("Redis")
            ?? configuration.GetSection(SchoolsNetOptions.SectionName)["RedisConnectionString"]
            ?? string.Empty;

        services.AddDbContext<PlatformDbContext>(options =>
            options.UseNpgsql(
                platformCs,
                npgsql => npgsql.MigrationsAssembly(typeof(PlatformDbContext).Assembly.GetName().Name)));

        services.AddSingleton<ISchoolDbContextFactory, SchoolDbContextFactory>();
        services.AddScoped<ISchoolDbContextAccessor, SchoolDbContextAccessor>();

        services.AddScoped<TenantContext>();
        services.AddScoped<ICurrentTenant>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<UserContext>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<UserContext>());

        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<ICountryRepository, CountryRepository>();
        services.AddScoped<ILanguageRepository, LanguageRepository>();
        services.AddScoped<ISchoolYearRepository, SchoolYearRepository>();
        services.AddScoped<ISchoolUserRepository, SchoolUserRepository>();
        services.AddScoped<IPupilRepository, PupilRepository>();
        services.AddScoped<IContactRepository, ContactRepository>();
        services.AddScoped<IStaffRepository, StaffRepository>();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<ITeachingGroupRepository, TeachingGroupRepository>();
        services.AddScoped<IAttendanceCodeRepository, AttendanceCodeRepository>();
        services.AddScoped<IAttendanceRegisterRepository, AttendanceRegisterRepository>();
        services.AddScoped<IBehaviourIncidentRepository, BehaviourIncidentRepository>();
        services.AddScoped<ISendPlanRepository, SendPlanRepository>();
        services.AddScoped<ISafeguardingConcernRepository, SafeguardingConcernRepository>();
        services.AddScoped<IPupilMealEligibilityRepository, PupilMealEligibilityRepository>();
        services.AddScoped<IMealRegisterRepository, MealRegisterRepository>();
        services.AddScoped<ICensusReturnRepository, CensusReturnRepository>();
        services.AddScoped<IStatutoryAssessmentRepository, StatutoryAssessmentRepository>();
        services.AddScoped<IAssessmentSubmissionRepository, AssessmentSubmissionRepository>();
        services.AddScoped<ICtfExportRepository, CtfExportRepository>();
        services.AddScoped<ICtfImportRepository, CtfImportRepository>();
        services.AddScoped<IS2STransferRepository, S2STransferRepository>();
        services.AddScoped<IReportRunRepository, ReportRunRepository>();
        services.AddScoped<ITrackerJudgementRepository, TrackerJudgementRepository>();
        services.AddScoped<IProgressRecordRepository, ProgressRecordRepository>();
        services.AddScoped<IAnalyticsInterventionRepository, AnalyticsInterventionRepository>();
        services.AddScoped<ISefEvidenceRepository, SefEvidenceRepository>();
        services.AddScoped<IExamEntryRepository, ExamEntryRepository>();
        services.AddScoped<ICommunicationMessageRepository, CommunicationMessageRepository>();
        services.AddScoped<ICustomRecipientListRepository, CustomRecipientListRepository>();
        services.AddScoped<ISchoolEventRepository, SchoolEventRepository>();
        services.AddScoped<IImprovementPriorityRepository, ImprovementPriorityRepository>();
        services.AddScoped<ILessonObservationRepository, LessonObservationRepository>();
        services.AddScoped<ICommunicationDispatcher, InProcessCommunicationDispatcher>();
        services.AddScoped<IMatSchoolSnapshotReader, MatSchoolSnapshotReader>();
        services.AddScoped<IMatTrackerSnapshotReader, MatTrackerSnapshotReader>();
        services.AddScoped<IModuleRepository, ModuleRepository>();
        services.AddScoped<ISchoolDbProvisioner, SchoolDbProvisioner>();

        services.AddHttpClient<IS2SClient, HttpS2SClient>();

        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();

        if (!string.IsNullOrWhiteSpace(redisCs))
        {
            services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisCs));
            services.AddSingleton<ISessionStore, RedisSessionStore>();
            services.AddSingleton<IOidcLoginStateStore, RedisOidcLoginStateStore>();
        }

        services.AddHttpClient<IOidcProtocolClient, OidcProtocolClient>();

        services.AddHostedService<SchemaMigrationHostedService>();
        services.AddHostedService<DemoDataSeeder>();

        services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
            .AddCheck<PlatformDbHealthCheck>("platform-db", tags: ["ready"])
            .AddCheck<RedisHealthCheck>("redis", tags: ["ready"]);

        return services;
    }
}
