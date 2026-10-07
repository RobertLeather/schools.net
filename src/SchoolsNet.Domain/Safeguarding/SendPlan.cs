using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Safeguarding;

public sealed class SendPlan : AggregateRoot
{
    public Guid PupilId { get; private set; }
    public string PlanType { get; private set; } = null!;
    public string Summary { get; private set; } = null!;
    public string Status { get; private set; } = ConcernStatuses.Open;
    public DateOnly? ReviewDate { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private SendPlan()
    {
    }

    private SendPlan(
        Guid id,
        Guid pupilId,
        string planType,
        string summary,
        string status,
        DateOnly? reviewDate) : base(id)
    {
        PupilId = pupilId;
        PlanType = planType;
        Summary = summary;
        Status = status;
        ReviewDate = reviewDate;
        var now = DateTimeOffset.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public static SendPlan Create(
        Guid pupilId,
        string planType,
        string summary,
        DateOnly? reviewDate = null,
        string status = ConcernStatuses.Open)
    {
        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (string.IsNullOrWhiteSpace(planType) || !SendPlanTypes.IsValid(planType))
        {
            throw new ArgumentException("Plan type is not recognised.", nameof(planType));
        }

        if (string.IsNullOrWhiteSpace(summary))
        {
            throw new ArgumentException("Summary is required.", nameof(summary));
        }

        if (string.IsNullOrWhiteSpace(status) || !ConcernStatuses.IsValid(status))
        {
            throw new ArgumentException("Status is not recognised.", nameof(status));
        }

        return new SendPlan(
            Guid.CreateVersion7(),
            pupilId,
            planType.Trim().ToLowerInvariant(),
            summary.Trim(),
            status.Trim().ToLowerInvariant(),
            reviewDate);
    }

    public void Update(string summary, DateOnly? reviewDate, string status)
    {
        if (string.IsNullOrWhiteSpace(summary))
        {
            throw new ArgumentException("Summary is required.", nameof(summary));
        }

        if (string.IsNullOrWhiteSpace(status) || !ConcernStatuses.IsValid(status))
        {
            throw new ArgumentException("Status is not recognised.", nameof(status));
        }

        Summary = summary.Trim();
        ReviewDate = reviewDate;
        Status = status.Trim().ToLowerInvariant();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
