using Microsoft.Extensions.Logging;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Communicate;

/// <summary>
/// Development dispatcher for COM-01. Records a successful send without a live SMTP/SMS provider.
/// </summary>
public sealed class InProcessCommunicationDispatcher : ICommunicationDispatcher
{
    private readonly ILogger<InProcessCommunicationDispatcher> _logger;

    public InProcessCommunicationDispatcher(ILogger<InProcessCommunicationDispatcher> logger) =>
        _logger = logger;

    public Task<CommunicationDispatchResult> SendAsync(
        string channel,
        string address,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _logger.LogInformation(
            "Queued {Channel} to {Address} subject {Subject} ({Length} chars).",
            channel,
            address,
            subject,
            body.Length);
        return Task.FromResult(new CommunicationDispatchResult(true, null));
    }
}
