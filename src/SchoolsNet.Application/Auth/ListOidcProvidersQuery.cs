using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Auth;

public sealed record OidcProviderDto(Guid Id, string Name, string ProviderType);

public sealed class ListOidcProvidersHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ISchoolUserRepository _users;

    public ListOidcProvidersHandler(ICurrentTenant currentTenant, ISchoolUserRepository users)
    {
        _currentTenant = currentTenant;
        _users = users;
    }

    public async Task<Result<IReadOnlyList<OidcProviderDto>>> HandleAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<IReadOnlyList<OidcProviderDto>>(
                AppErrorCodes.TenantNotResolved,
                "Tenant is not resolved.");
        }

        var configs = await _users.ListIdpConfigsAsync(cancellationToken);
        var dtos = configs
            .Where(c => c.IsEnabled && c.ProviderType == IdpProviderType.Oidc)
            .Select(c => new OidcProviderDto(c.Id, c.Name, c.ProviderType.ToString()))
            .ToList();

        return Result.Success<IReadOnlyList<OidcProviderDto>>(dtos);
    }
}
