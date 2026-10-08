using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Statutory;

public sealed class CensusValidationIssue : Entity
{
    public Guid CensusReturnId { get; private set; }
    public Guid? MemberId { get; private set; }
    public string Code { get; private set; } = null!;
    public string Severity { get; private set; } = CensusSeverities.Error;
    public string Message { get; private set; } = null!;
    public string? FieldName { get; private set; }

    private CensusValidationIssue()
    {
    }

    private CensusValidationIssue(
        Guid id,
        Guid censusReturnId,
        Guid? memberId,
        string code,
        string severity,
        string message,
        string? fieldName) : base(id)
    {
        CensusReturnId = censusReturnId;
        MemberId = memberId;
        Code = code;
        Severity = severity;
        Message = message;
        FieldName = fieldName;
    }

    public static CensusValidationIssue Create(
        Guid censusReturnId,
        string code,
        string severity,
        string message,
        Guid? memberId = null,
        string? fieldName = null)
    {
        if (censusReturnId == Guid.Empty)
        {
            throw new ArgumentException("Census return id is required.", nameof(censusReturnId));
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Issue code is required.", nameof(code));
        }

        if (severity is not CensusSeverities.Error and not CensusSeverities.Warning)
        {
            throw new ArgumentException("Severity must be error or warning.", nameof(severity));
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Message is required.", nameof(message));
        }

        return new CensusValidationIssue(
            Guid.CreateVersion7(),
            censusReturnId,
            memberId,
            code.Trim(),
            severity,
            message.Trim(),
            string.IsNullOrWhiteSpace(fieldName) ? null : fieldName.Trim().ToLowerInvariant());
    }
}
