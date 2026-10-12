using SchoolsNet.Application.Abstractions;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Common;

internal static class RequestGuard
{
    public static async Task<Result?> AttendanceAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.Attendance, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "Attendance module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> BehaviourAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.Behaviour, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "Behaviour module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> MealsAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.Meals, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "Meals module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> CensusAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.Census, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "Census module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> AssessmentsAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.Assessments, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "Assessments module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> TransfersAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.Transfers, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "Transfers module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> ReportingAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.Reporting, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "Reporting module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> TrackerAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.PassTracker, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "PASS Tracker module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> ProgressAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.PupilProgress, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "Pupil Progress module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> AnalyticsAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.PassAnalytics, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "PASS Analytics module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> ExamsAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.Exams, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "Exams module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> CommunicateAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.Communicate, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "Communicate module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> EventsAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.Events, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "Events module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> ObserveAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.PassObserve, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "PASS Observe module is not enabled.");
        }

        return null;
    }

    public static async Task<Result?> MatDashboardsAsync(
        ICurrentTenant tenant,
        ICurrentUser user,
        IModuleRepository modules,
        CancellationToken cancellationToken)
    {
        var ready = Ready(tenant, user);
        if (ready is not null)
        {
            return ready;
        }

        if (!await modules.IsEnabledAsync(ModuleRegistration.MatDashboards, cancellationToken))
        {
            return Result.Failure(AppErrorCodes.Forbidden, "MAT dashboards module is not enabled.");
        }

        return null;
    }

    public static Result? Ready(ICurrentTenant tenant, ICurrentUser user)
    {
        if (!tenant.IsResolved)
        {
            return Result.Failure(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!user.IsAuthenticated)
        {
            return Result.Failure(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        return null;
    }
}
