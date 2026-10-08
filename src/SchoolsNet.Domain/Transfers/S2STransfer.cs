using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Transfers;

/// <summary>XFR-03: School to School exchange attempt for a CTF artefact.</summary>
public sealed class S2STransfer : AggregateRoot
{
    public Guid CtfExportId { get; private set; }
    public string Endpoint { get; private set; } = null!;
    public string Status { get; private set; } = S2STransferStatuses.Failed;
    public int? HttpStatusCode { get; private set; }
    public string Summary { get; private set; } = null!;
    public Guid SentByUserId { get; private set; }
    public DateTimeOffset SentAt { get; private set; }

    private S2STransfer()
    {
    }

    private S2STransfer(
        Guid id,
        Guid ctfExportId,
        string endpoint,
        string status,
        int? httpStatusCode,
        string summary,
        Guid sentByUserId) : base(id)
    {
        CtfExportId = ctfExportId;
        Endpoint = endpoint;
        Status = status;
        HttpStatusCode = httpStatusCode;
        Summary = summary;
        SentByUserId = sentByUserId;
        SentAt = DateTimeOffset.UtcNow;
    }

    public static S2STransfer Record(
        Guid ctfExportId,
        string endpoint,
        bool succeeded,
        int? httpStatusCode,
        string summary,
        Guid sentByUserId)
    {
        if (ctfExportId == Guid.Empty)
        {
            throw new ArgumentException("CTF export id is required.", nameof(ctfExportId));
        }

        if (string.IsNullOrWhiteSpace(endpoint))
        {
            throw new ArgumentException("S2S endpoint is required.", nameof(endpoint));
        }

        if (sentByUserId == Guid.Empty)
        {
            throw new ArgumentException("Sent-by user id is required.", nameof(sentByUserId));
        }

        if (string.IsNullOrWhiteSpace(summary))
        {
            throw new ArgumentException("Summary is required.", nameof(summary));
        }

        return new S2STransfer(
            Guid.CreateVersion7(),
            ctfExportId,
            endpoint.Trim(),
            succeeded ? S2STransferStatuses.Sent : S2STransferStatuses.Failed,
            httpStatusCode,
            summary.Trim(),
            sentByUserId);
    }
}
