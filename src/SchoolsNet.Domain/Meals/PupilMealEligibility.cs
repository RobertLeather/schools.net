using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Meals;

/// <summary>MEAL-02: FSM/eligibility marker and default meal choice for a pupil.</summary>
public sealed class PupilMealEligibility : AggregateRoot
{
    public Guid PupilId { get; private set; }
    public string Status { get; private set; } = MealEligibilityStatuses.None;
    public string DefaultChoice { get; private set; } = MealChoices.Hot;
    public string? EvidenceNotes { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public Guid UpdatedByUserId { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private PupilMealEligibility()
    {
    }

    private PupilMealEligibility(
        Guid id,
        Guid pupilId,
        string status,
        string defaultChoice,
        string? evidenceNotes,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        Guid updatedByUserId) : base(id)
    {
        PupilId = pupilId;
        Status = status;
        DefaultChoice = defaultChoice;
        EvidenceNotes = evidenceNotes;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        UpdatedByUserId = updatedByUserId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public static PupilMealEligibility Record(
        Guid pupilId,
        string status,
        string defaultChoice,
        Guid updatedByUserId,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo = null,
        string? evidenceNotes = null)
    {
        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (updatedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Updated-by user id is required.", nameof(updatedByUserId));
        }

        if (!MealEligibilityStatuses.IsValid(status))
        {
            throw new ArgumentException("Eligibility status is not recognised.", nameof(status));
        }

        if (!MealChoices.IsValid(defaultChoice))
        {
            throw new ArgumentException("Default meal choice is not recognised.", nameof(defaultChoice));
        }

        if (effectiveTo is not null && effectiveTo < effectiveFrom)
        {
            throw new ArgumentException("Effective-to cannot be before effective-from.", nameof(effectiveTo));
        }

        var eligibility = new PupilMealEligibility(
            Guid.CreateVersion7(),
            pupilId,
            MealEligibilityStatuses.Normalise(status),
            MealChoices.Normalise(defaultChoice),
            string.IsNullOrWhiteSpace(evidenceNotes) ? null : evidenceNotes.Trim(),
            effectiveFrom,
            effectiveTo,
            updatedByUserId);

        eligibility.Raise(new MealEligibilityUpdated(pupilId, eligibility.Status, eligibility.DefaultChoice));
        return eligibility;
    }

    public void Update(
        string status,
        string defaultChoice,
        Guid updatedByUserId,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo = null,
        string? evidenceNotes = null)
    {
        if (updatedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Updated-by user id is required.", nameof(updatedByUserId));
        }

        if (!MealEligibilityStatuses.IsValid(status))
        {
            throw new ArgumentException("Eligibility status is not recognised.", nameof(status));
        }

        if (!MealChoices.IsValid(defaultChoice))
        {
            throw new ArgumentException("Default meal choice is not recognised.", nameof(defaultChoice));
        }

        if (effectiveTo is not null && effectiveTo < effectiveFrom)
        {
            throw new ArgumentException("Effective-to cannot be before effective-from.", nameof(effectiveTo));
        }

        Status = MealEligibilityStatuses.Normalise(status);
        DefaultChoice = MealChoices.Normalise(defaultChoice);
        EvidenceNotes = string.IsNullOrWhiteSpace(evidenceNotes) ? null : evidenceNotes.Trim();
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        UpdatedByUserId = updatedByUserId;
        UpdatedAt = DateTimeOffset.UtcNow;
        Raise(new MealEligibilityUpdated(PupilId, Status, DefaultChoice));
    }

    public bool IsActiveOn(DateOnly date) =>
        date >= EffectiveFrom && (EffectiveTo is null || date <= EffectiveTo);

    public string ChoiceFor(DateOnly date) =>
        IsActiveOn(date) ? DefaultChoice : MealChoices.None;
}
