namespace SchoolsNet.Application.Abstractions;

public interface ICurrentTenant
{
    Guid? TenantId { get; }
    string? Slug { get; }
    string? DatabaseName { get; }
    string DefaultLanguage { get; }
    bool IsResolved { get; }
}
