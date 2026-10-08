using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Meals;

public sealed class MealChoiceEntry : Entity
{
    public Guid RegisterId { get; private set; }
    public Guid PupilId { get; private set; }
    public string Choice { get; private set; } = null!;
    public bool IsException { get; private set; }
    public string? Notes { get; private set; }
    public Guid RecordedByUserId { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }

    private MealChoiceEntry()
    {
    }

    private MealChoiceEntry(
        Guid id,
        Guid registerId,
        Guid pupilId,
        string choice,
        bool isException,
        string? notes,
        Guid recordedByUserId) : base(id)
    {
        RegisterId = registerId;
        PupilId = pupilId;
        Choice = choice;
        IsException = isException;
        Notes = notes;
        RecordedByUserId = recordedByUserId;
        RecordedAt = DateTimeOffset.UtcNow;
    }

    public static MealChoiceEntry Create(
        Guid registerId,
        Guid pupilId,
        string choice,
        bool isException,
        string? notes,
        Guid recordedByUserId)
    {
        if (registerId == Guid.Empty)
        {
            throw new ArgumentException("Register id is required.", nameof(registerId));
        }

        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        return new MealChoiceEntry(
            Guid.CreateVersion7(),
            registerId,
            pupilId,
            MealChoices.Normalise(choice),
            isException,
            string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            recordedByUserId);
    }

    public void Amend(string choice, bool isException, string? notes, Guid recordedByUserId)
    {
        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        Choice = MealChoices.Normalise(choice);
        IsException = isException;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        RecordedByUserId = recordedByUserId;
        RecordedAt = DateTimeOffset.UtcNow;
    }
}
