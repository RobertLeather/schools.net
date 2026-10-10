using System.Text.RegularExpressions;
using SchoolsNet.Domain.Common;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Domain.Exams;

/// <summary>ESS-01: a GCSE or A-level entry, optional result, or withdrawal.</summary>
public sealed class ExamEntry : AggregateRoot
{
    public Guid PupilId { get; private set; }
    public string Qualification { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string Series { get; private set; } = null!;
    public string EntryCode { get; private set; } = null!;
    public string KeyStage { get; private set; } = null!;
    public string Status { get; private set; } = null!;
    public string? ResultGrade { get; private set; }
    public Guid RecordedByUserId { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private ExamEntry()
    {
    }

    private ExamEntry(
        Guid id,
        Guid pupilId,
        string qualification,
        string subject,
        string series,
        string entryCode,
        string keyStage,
        Guid recordedByUserId) : base(id)
    {
        PupilId = pupilId;
        Qualification = qualification;
        Subject = subject;
        Series = series;
        EntryCode = entryCode;
        KeyStage = keyStage;
        Status = ExamEntryStatuses.Entered;
        RecordedByUserId = recordedByUserId;
        var now = DateTimeOffset.UtcNow;
        RecordedAt = now;
        UpdatedAt = now;
    }

    public static ExamEntry Enter(
        Guid pupilId,
        string qualification,
        string subject,
        string series,
        string entryCode,
        string keyStage,
        Guid recordedByUserId)
    {
        if (pupilId == Guid.Empty)
        {
            throw new ArgumentException("Pupil id is required.", nameof(pupilId));
        }

        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        var normalisedQualification = ExamQualifications.Normalise(qualification);
        if (!ExamQualifications.IsValid(normalisedQualification))
        {
            throw new ArgumentException("Qualification is not recognised.", nameof(qualification));
        }

        var normalisedKeyStage = SecondaryKeyStages.Normalise(keyStage);
        if (!ExamQualifications.MatchesKeyStage(normalisedQualification, normalisedKeyStage))
        {
            throw new ArgumentException("Qualification does not match the pupil key stage.", nameof(qualification));
        }

        var normalisedSubject = ProgressSubjects.Normalise(subject);
        if (!ProgressSubjects.IsValid(normalisedSubject))
        {
            throw new ArgumentException("Subject is not recognised.", nameof(subject));
        }

        var entry = new ExamEntry(
            Guid.CreateVersion7(),
            pupilId,
            normalisedQualification,
            normalisedSubject,
            ExamSeries.Normalise(series),
            ExamSeries.NormaliseEntryCode(entryCode),
            normalisedKeyStage,
            recordedByUserId);
        entry.Raise(new ExamEntered(entry.Id, pupilId, entry.Qualification, entry.Subject, entry.Series));
        return entry;
    }

    public void RecordResult(string grade, Guid recordedByUserId)
    {
        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        if (Status != ExamEntryStatuses.Entered)
        {
            throw new InvalidOperationException("Only an entered exam can receive a result.");
        }

        if (!ProgressGrades.IsValid(KeyStage, grade))
        {
            throw new ArgumentException("Result grade is not valid for the qualification.", nameof(grade));
        }

        ResultGrade = ProgressGrades.Normalise(grade);
        Status = ExamEntryStatuses.Resulted;
        RecordedByUserId = recordedByUserId;
        UpdatedAt = DateTimeOffset.UtcNow;
        Raise(new ExamResultRecorded(Id, PupilId, ResultGrade));
    }

    public void Withdraw(Guid recordedByUserId)
    {
        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        if (Status != ExamEntryStatuses.Entered)
        {
            throw new InvalidOperationException("Only an entered exam can be withdrawn.");
        }

        Status = ExamEntryStatuses.Withdrawn;
        RecordedByUserId = recordedByUserId;
        UpdatedAt = DateTimeOffset.UtcNow;
        Raise(new ExamWithdrawn(Id, PupilId));
    }
}

public static class ExamQualifications
{
    public const string Gcse = "gcse";
    public const string ALevel = "a_level";

    public static readonly IReadOnlyList<string> All = [Gcse, ALevel];

    public static bool IsValid(string qualification) =>
        All.Contains(Normalise(qualification), StringComparer.Ordinal);

    public static string Normalise(string qualification)
    {
        if (string.IsNullOrWhiteSpace(qualification))
        {
            throw new ArgumentException("Qualification is required.", nameof(qualification));
        }

        var trimmed = qualification.Trim().ToLowerInvariant().Replace(" ", "_").Replace("-", "_");
        return trimmed switch
        {
            "a" or "alevel" or "a_levels" => ALevel,
            _ => trimmed
        };
    }

    public static bool MatchesKeyStage(string qualification, string keyStage) =>
        (Normalise(qualification), SecondaryKeyStages.Normalise(keyStage)) switch
        {
            (Gcse, SecondaryKeyStages.KeyStage4) => true,
            (ALevel, SecondaryKeyStages.KeyStage5) => true,
            _ => false
        };
}

public static class ExamEntryStatuses
{
    public const string Entered = "entered";
    public const string Withdrawn = "withdrawn";
    public const string Resulted = "resulted";
}

public static partial class ExamSeries
{
    public static string Normalise(string series)
    {
        if (string.IsNullOrWhiteSpace(series))
        {
            throw new ArgumentException("Series is required.", nameof(series));
        }

        var trimmed = series.Trim().ToLowerInvariant().Replace(" ", string.Empty);
        var summerMonth = SummerMonthPattern().Match(trimmed);
        if (summerMonth.Success)
        {
            return $"{summerMonth.Groups[1].Value}-06";
        }

        var named = NamedSummerPattern().Match(trimmed);
        if (named.Success)
        {
            var year = named.Groups[1].Success ? named.Groups[1].Value : named.Groups[2].Value;
            return $"{year}-06";
        }

        throw new ArgumentException("Series must be a summer series such as 2027-06.", nameof(series));
    }

    public static string NormaliseEntryCode(string entryCode)
    {
        if (string.IsNullOrWhiteSpace(entryCode))
        {
            throw new ArgumentException("Entry code is required.", nameof(entryCode));
        }

        var trimmed = entryCode.Trim().ToUpperInvariant();
        if (trimmed.Length is < 2 or > 12 || trimmed.Any(c => !char.IsLetterOrDigit(c)))
        {
            throw new ArgumentException("Entry code must be 2–12 letters or digits.", nameof(entryCode));
        }

        return trimmed;
    }

    [GeneratedRegex(@"^(\d{4})-0?6$")]
    private static partial Regex SummerMonthPattern();

    [GeneratedRegex(@"^summer-?(\d{4})$|^(\d{4})summer$")]
    private static partial Regex NamedSummerPattern();
}

public sealed record ExamEntered(
    Guid ExamEntryId,
    Guid PupilId,
    string Qualification,
    string Subject,
    string Series) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record ExamResultRecorded(Guid ExamEntryId, Guid PupilId, string Grade) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record ExamWithdrawn(Guid ExamEntryId, Guid PupilId) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
