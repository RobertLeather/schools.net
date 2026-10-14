using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tenancy;

public sealed record UpdateTenantCountryCommand(Guid CountryId);

public sealed class UpdateTenantCountryHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ITenantRepository _tenants;
    private readonly ICountryRepository _countries;
    private readonly ILanguageRepository _languages;
    private readonly IAuditWriter _audit;

    public UpdateTenantCountryHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ITenantRepository tenants,
        ICountryRepository countries,
        ILanguageRepository languages,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _tenants = tenants;
        _countries = countries;
        _languages = languages;
        _audit = audit;
    }

    public async Task<Result<TenantDto>> HandleAsync(
        UpdateTenantCountryCommand command,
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
                "Insufficient permissions to set the school country.");
        }

        var tenant = await _tenants.GetByIdAsync(_currentTenant.TenantId.Value, cancellationToken);
        if (tenant is null || tenant.IsDeleted)
        {
            return Result.Failure<TenantDto>(AppErrorCodes.TenantNotFound, "Tenant was not found.");
        }

        var country = await _countries.GetByIdAsync(command.CountryId, cancellationToken);
        if (country is null || country.IsDeleted)
        {
            return Result.Failure<TenantDto>(AppErrorCodes.ValidationFailed, "The selected country was not found.");
        }

        tenant.SetCountry(country.Id);
        var countryLanguages = await _languages.ListByCountryIdAsync(country.Id, cancellationToken);
        var validLanguages = countryLanguages
            .Where(language => !language.IsDeleted)
            .ToList();
        if (validLanguages.Count > 0
            && validLanguages.All(language => !string.Equals(
                language.CultureCode,
                tenant.DefaultLanguage,
                StringComparison.OrdinalIgnoreCase)))
        {
            tenant.SetDefaultLanguage(validLanguages[0].CultureCode);
        }

        await _tenants.UpdateAsync(tenant, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "tenant.country_updated",
                "Tenant",
                $"Country set to {country.Name}.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: tenant.Id),
            cancellationToken);

        return Result.Success(TenantMapper.ToDto(tenant));
    }
}
