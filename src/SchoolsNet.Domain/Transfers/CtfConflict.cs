using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Transfers;

public sealed class CtfConflict : Entity
{
    public Guid ImportId { get; private set; }
    public Guid? ExistingPupilId { get; private set; }
    public string? IncomingUpn { get; private set; }
    public string IncomingGivenName { get; private set; } = null!;
    public string IncomingFamilyName { get; private set; } = null!;
    public string? IncomingDateOfBirth { get; private set; }
    public string Reason { get; private set; } = null!;
    public string Resolution { get; private set; } = CtfConflictResolutions.Pending;
    public Guid? ResolvedByUserId { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }

    private CtfConflict()
    {
    }

    private CtfConflict(
        Guid id,
        Guid importId,
        Guid? existingPupilId,
        string? incomingUpn,
        string incomingGivenName,
        string incomingFamilyName,
        string? incomingDateOfBirth,
        string reason) : base(id)
    {
        ImportId = importId;
        ExistingPupilId = existingPupilId;
        IncomingUpn = incomingUpn;
        IncomingGivenName = incomingGivenName;
        IncomingFamilyName = incomingFamilyName;
        IncomingDateOfBirth = incomingDateOfBirth;
        Reason = reason;
    }

    public static CtfConflict Create(
        Guid importId,
        Guid? existingPupilId,
        CtfPupilRecord incoming,
        string reason)
    {
        ArgumentNullException.ThrowIfNull(incoming);
        if (importId == Guid.Empty)
        {
            throw new ArgumentException("Import id is required.", nameof(importId));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Conflict reason is required.", nameof(reason));
        }

        return new CtfConflict(
            Guid.CreateVersion7(),
            importId,
            existingPupilId,
            incoming.Upn,
            incoming.GivenName,
            incoming.FamilyName,
            incoming.DateOfBirth?.ToString("yyyy-MM-dd"),
            reason.Trim());
    }

    public void Resolve(string resolution, Guid userId)
    {
        if (resolution is not CtfConflictResolutions.Skip and not CtfConflictResolutions.Overwrite)
        {
            throw new ArgumentException("Resolution must be skip or overwrite.", nameof(resolution));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Resolved-by user id is required.", nameof(userId));
        }

        Resolution = resolution;
        ResolvedByUserId = userId;
        ResolvedAt = DateTimeOffset.UtcNow;
    }
}
