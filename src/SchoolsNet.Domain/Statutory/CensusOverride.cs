using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Statutory;

/// <summary>STAT-05: audited manual override of a collected census field.</summary>
public sealed class CensusOverride : Entity
{
    public Guid CensusReturnId { get; private set; }
    public Guid MemberId { get; private set; }
    public string FieldName { get; private set; } = null!;
    public string? PreviousValue { get; private set; }
    public string? OverrideValue { get; private set; }
    public string Reason { get; private set; } = null!;
    public Guid RecordedByUserId { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }

    private CensusOverride()
    {
    }

    private CensusOverride(
        Guid id,
        Guid censusReturnId,
        Guid memberId,
        string fieldName,
        string? previousValue,
        string? overrideValue,
        string reason,
        Guid recordedByUserId) : base(id)
    {
        CensusReturnId = censusReturnId;
        MemberId = memberId;
        FieldName = fieldName;
        PreviousValue = previousValue;
        OverrideValue = overrideValue;
        Reason = reason;
        RecordedByUserId = recordedByUserId;
        RecordedAt = DateTimeOffset.UtcNow;
    }

    public static CensusOverride Create(
        Guid censusReturnId,
        Guid memberId,
        string fieldName,
        string? previousValue,
        string? overrideValue,
        string reason,
        Guid recordedByUserId)
    {
        if (censusReturnId == Guid.Empty)
        {
            throw new ArgumentException("Census return id is required.", nameof(censusReturnId));
        }

        if (memberId == Guid.Empty)
        {
            throw new ArgumentException("Member id is required.", nameof(memberId));
        }

        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Override reason is required.", nameof(reason));
        }

        return new CensusOverride(
            Guid.CreateVersion7(),
            censusReturnId,
            memberId,
            CensusFieldNames.Normalise(fieldName),
            string.IsNullOrWhiteSpace(previousValue) ? null : previousValue.Trim(),
            string.IsNullOrWhiteSpace(overrideValue) ? null : overrideValue.Trim(),
            reason.Trim(),
            recordedByUserId);
    }
}
