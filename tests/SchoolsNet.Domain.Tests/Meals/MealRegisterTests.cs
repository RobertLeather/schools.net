using SchoolsNet.Domain.Meals;

namespace SchoolsNet.Domain.Tests.Meals;

public sealed class MealRegisterTests
{
    [Fact]
    public void Open_creates_register_and_raises_event()
    {
        var userId = Guid.CreateVersion7();
        var date = new DateOnly(2026, 10, 8);

        var register = MealRegister.Open(date, userId);

        Assert.Equal(date, register.ServiceDate);
        Assert.Equal(MealRegisterStatuses.Open, register.Status);
        Assert.Empty(register.Choices);
        Assert.Single(register.DomainEvents.OfType<MealRegisterOpened>());
    }

    [Fact]
    public void SaveChoices_marks_exceptions_from_defaults()
    {
        var userId = Guid.CreateVersion7();
        var pupilA = Guid.CreateVersion7();
        var pupilB = Guid.CreateVersion7();
        var register = MealRegister.Open(new DateOnly(2026, 10, 8), userId);
        var defaults = new Dictionary<Guid, string>
        {
            [pupilA] = MealChoices.Hot,
            [pupilB] = MealChoices.Packed
        };

        register.SaveChoices(
            [
                new MealChoiceInput(pupilA, MealChoices.Hot, null),
                new MealChoiceInput(pupilB, MealChoices.Hot, "kitchen swap")
            ],
            defaults,
            userId);

        Assert.Equal(MealRegisterStatuses.Taken, register.Status);
        Assert.False(register.Choices.Single(c => c.PupilId == pupilA).IsException);
        var exception = register.Choices.Single(c => c.PupilId == pupilB);
        Assert.True(exception.IsException);
        Assert.Equal(MealChoices.Hot, exception.Choice);
        Assert.Single(register.DomainEvents.OfType<MealRegisterTaken>());
    }

    [Fact]
    public void SaveChoices_rejects_duplicate_pupils()
    {
        var userId = Guid.CreateVersion7();
        var pupilId = Guid.CreateVersion7();
        var register = MealRegister.Open(new DateOnly(2026, 10, 8), userId);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            register.SaveChoices(
                [
                    new MealChoiceInput(pupilId, MealChoices.Hot, null),
                    new MealChoiceInput(pupilId, MealChoices.Packed, null)
                ],
                new Dictionary<Guid, string>(),
                userId));

        Assert.Contains("one meal choice", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Eligibility_rejects_inverted_dates()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            PupilMealEligibility.Record(
                Guid.CreateVersion7(),
                MealEligibilityStatuses.Fsm,
                MealChoices.Hot,
                Guid.CreateVersion7(),
                new DateOnly(2026, 10, 8),
                new DateOnly(2026, 9, 1)));

        Assert.Equal("effectiveTo", ex.ParamName);
    }

    [Fact]
    public void Counts_group_by_day_choice_and_eligibility()
    {
        var userId = Guid.CreateVersion7();
        var fsmPupil = Guid.CreateVersion7();
        var paidPupil = Guid.CreateVersion7();
        var register = MealRegister.Open(new DateOnly(2026, 10, 8), userId);
        register.SaveChoices(
            [
                new MealChoiceInput(fsmPupil, MealChoices.Hot, null),
                new MealChoiceInput(paidPupil, MealChoices.Packed, null)
            ],
            new Dictionary<Guid, string>
            {
                [fsmPupil] = MealChoices.Hot,
                [paidPupil] = MealChoices.Packed
            },
            userId);

        var eligibility = new Dictionary<Guid, PupilMealEligibility>
        {
            [fsmPupil] = PupilMealEligibility.Record(
                fsmPupil, MealEligibilityStatuses.Fsm, MealChoices.Hot, userId, new DateOnly(2026, 9, 1)),
            [paidPupil] = PupilMealEligibility.Record(
                paidPupil, MealEligibilityStatuses.Paid, MealChoices.Packed, userId, new DateOnly(2026, 9, 1))
        };

        var summary = MealCountsCalculator.Summarise([register], eligibility);

        Assert.Equal(2, summary.Rows.Count);
        Assert.Equal(1, summary.ByChoice.Single(c => c.Choice == MealChoices.Hot).Count);
        Assert.Equal(1, summary.ByEligibility.Single(e => e.Eligibility == MealEligibilityStatuses.Fsm).Count);
    }
}
