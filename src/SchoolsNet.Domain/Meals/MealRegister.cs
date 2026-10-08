using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Meals;

/// <summary>MEAL-01: school-wide daily meal register with default choices plus exceptions.</summary>
public sealed class MealRegister : AggregateRoot
{
    public DateOnly ServiceDate { get; private set; }
    public string Status { get; private set; } = MealRegisterStatuses.Open;
    public Guid TakenByUserId { get; private set; }
    public DateTimeOffset? TakenAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private readonly List<MealChoiceEntry> _choices = [];
    public IReadOnlyList<MealChoiceEntry> Choices => _choices;

    private MealRegister()
    {
    }

    private MealRegister(Guid id, DateOnly serviceDate, Guid takenByUserId) : base(id)
    {
        ServiceDate = serviceDate;
        TakenByUserId = takenByUserId;
        var now = DateTimeOffset.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public static MealRegister Open(DateOnly serviceDate, Guid takenByUserId)
    {
        if (takenByUserId == Guid.Empty)
        {
            throw new ArgumentException("Taken-by user id is required.", nameof(takenByUserId));
        }

        var register = new MealRegister(Guid.CreateVersion7(), serviceDate, takenByUserId);
        register.Raise(new MealRegisterOpened(register.Id, serviceDate));
        return register;
    }

    public void SaveChoices(
        IEnumerable<MealChoiceInput> inputs,
        IReadOnlyDictionary<Guid, string> defaultChoices,
        Guid userId)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(defaultChoices);

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        var seen = new HashSet<Guid>();
        foreach (var input in inputs)
        {
            if (input.PupilId == Guid.Empty)
            {
                throw new ArgumentException("Each meal choice must include a pupil id.");
            }

            if (!seen.Add(input.PupilId))
            {
                throw new InvalidOperationException("A pupil can only have one meal choice on a register.");
            }

            if (!MealChoices.IsValid(input.Choice))
            {
                throw new ArgumentException("Unknown meal choice.", nameof(inputs));
            }

            var choice = MealChoices.Normalise(input.Choice);
            var defaultChoice = defaultChoices.TryGetValue(input.PupilId, out var stored)
                ? stored
                : MealChoices.Hot;
            var isException = !string.Equals(choice, defaultChoice, StringComparison.OrdinalIgnoreCase);
            var existing = _choices.FirstOrDefault(c => c.PupilId == input.PupilId);
            if (existing is null)
            {
                _choices.Add(MealChoiceEntry.Create(Id, input.PupilId, choice, isException, input.Notes, userId));
            }
            else
            {
                existing.Amend(choice, isException, input.Notes, userId);
            }
        }

        Status = MealRegisterStatuses.Taken;
        TakenByUserId = userId;
        TakenAt = DateTimeOffset.UtcNow;
        Touch();
        Raise(new MealRegisterTaken(Id, _choices.Count));
    }

    public void Reopen()
    {
        Status = MealRegisterStatuses.Open;
        Touch();
    }

    public void HydrateChoices(IEnumerable<MealChoiceEntry> choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        _choices.Clear();
        _choices.AddRange(choices);
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
