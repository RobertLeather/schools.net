using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tenancy;

public sealed record GetTenantBySlugQuery(string Slug);

public sealed class GetTenantBySlugHandler
{
    private readonly ITenantRepository _tenants;

    public GetTenantBySlugHandler(ITenantRepository tenants) => _tenants = tenants;

    public async Task<Result<TenantDto>> HandleAsync(
        GetTenantBySlugQuery query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.Slug))
        {
            return Result.Failure<TenantDto>(AppErrorCodes.ValidationFailed, "Slug is required.");
        }

        TenantSlug slug;
        try
        {
            slug = TenantSlug.Create(query.Slug);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<TenantDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        var tenant = await _tenants.GetBySlugAsync(slug, cancellationToken);
        if (tenant is null || tenant.IsDeleted)
        {
            return Result.Failure<TenantDto>(AppErrorCodes.TenantNotFound, "Tenant was not found.");
        }

        return Result.Success(TenantMapper.ToDto(tenant));
    }
}
