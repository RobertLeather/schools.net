namespace SchoolsNet.Domain.Ports;

public sealed record S2SSendResult(bool Succeeded, int? StatusCode, string Summary, string Endpoint);

/// <summary>XFR-03: School to School transport. Credentials come from secrets, never from the request.</summary>
public interface IS2SClient
{
    bool IsConfigured { get; }

    string Endpoint { get; }

    Task<S2SSendResult> SendAsync(string xml, string fileName, CancellationToken cancellationToken = default);
}
