namespace SchoolsNet.Application.Meals;

public sealed record MealChoiceOptionDto(string Code, string Description);

public sealed record MealEligibilityDto(
    Guid Id,
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string Status,
    string DefaultChoice,
    string? EvidenceNotes,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);

public sealed record MealChoiceDto(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string Choice,
    bool IsException,
    string? Notes,
    string Eligibility);

public sealed record MealRegisterDto(
    Guid Id,
    DateOnly ServiceDate,
    string Status,
    Guid TakenByUserId,
    DateTimeOffset? TakenAt,
    IReadOnlyList<MealChoiceDto> Choices);

public sealed record MealRegisterSummaryDto(
    Guid Id,
    DateOnly ServiceDate,
    string Status,
    int ChoiceCount);

public sealed record MealCountRowDto(DateOnly ServiceDate, string Choice, string Eligibility, int Count);

public sealed record MealChoiceTotalDto(string Choice, int Count);

public sealed record MealEligibilityTotalDto(string Eligibility, int Count);

public sealed record MealReportDto(
    DateOnly From,
    DateOnly To,
    IReadOnlyList<MealCountRowDto> Rows,
    IReadOnlyList<MealChoiceTotalDto> ByChoice,
    IReadOnlyList<MealEligibilityTotalDto> ByEligibility);
