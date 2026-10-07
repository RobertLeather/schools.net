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
