using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tenancy;

public sealed class ProvisionTenantHandler
{
    private readonly ITenantRepository _tenants;
    private readonly ISchoolDbProvisioner _provisioner;

    public ProvisionTenantHandler(ITenantRepository tenants, ISchoolDbProvisioner provisioner)
    {
        _tenants = tenants;
        _provisioner = provisioner;
    }

    public async Task<Result<TenantDto>> HandleAsync(
        ProvisionTenantCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Slug))
        {
            return Result.Failure<TenantDto>(AppErrorCodes.ValidationFailed, "Slug is required.");
        }

        if (string.IsNullOrWhiteSpace(command.Name))
        {
            return Result.Failure<TenantDto>(AppErrorCodes.ValidationFailed, "Name is required.");
        }

        TenantSlug slug;
        try
        {
            slug = TenantSlug.Create(command.Slug);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<TenantDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        var existing = await _tenants.GetBySlugAsync(slug, cancellationToken);
        if (existing is not null)
        {
            return Result.Failure<TenantDto>(AppErrorCodes.TenantExists, "A tenant with this slug already exists.");
        }

        Tenant tenant;
        try
        {
            tenant = Tenant.Provision(
                slug,
                command.Name,
                command.Phase,
                command.Urn,
                command.LaEstab,
                command.DefaultLanguage,
                command.MatId);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<TenantDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _provisioner.CreateDatabaseAsync(tenant.DatabaseName, cancellationToken);
        await _provisioner.MigrateSchoolSchemaAsync(tenant.DatabaseName, cancellationToken);

        tenant.Activate();
        await _tenants.AddAsync(tenant, cancellationToken);

        return Result.Success(TenantMapper.ToDto(tenant));
    }
}
