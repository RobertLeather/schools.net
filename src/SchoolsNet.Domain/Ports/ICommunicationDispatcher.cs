namespace SchoolsNet.Domain.Ports;

/// <summary>
/// COM-01 outbound email/SMS port. Implementations may queue to a provider;
/// the in-process dispatcher records a successful send for development.
/// </summary>
public interface ICommunicationDispatcher
{
    Task<CommunicationDispatchResult> SendAsync(
        string channel,
        string address,
        string subject,
        string body,
        CancellationToken cancellationToken = default);
}

public sealed record CommunicationDispatchResult(bool Succeeded, string? Error);
