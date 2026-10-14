using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tenancy;

public sealed record UpdateTenantDefaultLanguageCommand(string Language);

public sealed class UpdateTenantDefaultLanguageHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ITenantRepository _tenants;
    private readonly ILanguageRepository _languages;
    private readonly IAuditWriter _audit;

    public UpdateTenantDefaultLanguageHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ITenantRepository tenants,
        ILanguageRepository languages,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _tenants = tenants;
        _languages = languages;
        _audit = audit;
    }

    public async Task<Result<TenantDto>> HandleAsync(
        UpdateTenantDefaultLanguageCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved || _currentTenant.TenantId is null)
        {
            return Result.Failure<TenantDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<TenantDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        if (!RoleFieldFilter.IsSchoolAdmin(_currentUser.Roles))
        {
            return Result.Failure<TenantDto>(
                AppErrorCodes.Forbidden,
                "Insufficient permissions to set the school default language.");
        }

        var tenant = await _tenants.GetByIdAsync(_currentTenant.TenantId.Value, cancellationToken);
        if (tenant is null || tenant.IsDeleted)
        {
            return Result.Failure<TenantDto>(AppErrorCodes.TenantNotFound, "Tenant was not found.");
        }

        if (tenant.CountryId is not Guid countryId)
        {
            return Result.Failure<TenantDto>(AppErrorCodes.ValidationFailed, "Set a country before choosing a default language.");
        }

        var language = await _languages.GetByCultureCodeAsync(countryId, command.Language, cancellationToken);
        if (language is null)
        {
            return Result.Failure<TenantDto>(
                AppErrorCodes.ValidationFailed,
                "The selected language is not available for this country.");
        }

        tenant.SetDefaultLanguage(language.CultureCode);
        await _tenants.UpdateAsync(tenant, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "tenant.default_language_updated",
                "Tenant",
                $"Default language set to {tenant.DefaultLanguage}.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: tenant.Id),
            cancellationToken);

        return Result.Success(TenantMapper.ToDto(tenant));
    }
}
