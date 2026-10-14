namespace SchoolsNet.Application.Abstractions;

public interface ICurrentTenant
{
    Guid? TenantId { get; }
    string? Slug { get; }
    string? DatabaseName { get; }
    Guid? MatId { get; }
    Guid? CountryId { get; }
    string DefaultLanguage { get; }
    bool IsResolved { get; }
}
