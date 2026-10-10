using SchoolsNet.Domain.Common;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Domain.Analytics;

/// <summary>SECND-01: a self-evaluation evidence statement recorded by SLT.</summary>
public sealed class SefEvidence : AggregateRoot
{
    public string AcademicYear { get; private set; } = null!;
    public string KeyStage { get; private set; } = null!;
    public string Aspect { get; private set; } = null!;
    public string Judgement { get; private set; } = null!;
    public string Statement { get; private set; } = null!;
    public Guid RecordedByUserId { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }

    private SefEvidence()
    {
    }

    private SefEvidence(
        Guid id,
        string academicYear,
        string keyStage,
        string aspect,
        string judgement,
        string statement,
        Guid recordedByUserId) : base(id)
    {
        AcademicYear = academicYear;
        KeyStage = keyStage;
        Aspect = aspect;
        Judgement = judgement;
        Statement = statement;
        RecordedByUserId = recordedByUserId;
        RecordedAt = DateTimeOffset.UtcNow;
    }

    public static SefEvidence Record(
        string academicYear,
        string keyStage,
        string aspect,
        string judgement,
        string statement,
        Guid recordedByUserId)
    {
        if (recordedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Recorded-by user id is required.", nameof(recordedByUserId));
        }

        if (string.IsNullOrWhiteSpace(academicYear))
        {
            throw new ArgumentException("Academic year is required.", nameof(academicYear));
        }

        var scope = SefScopes.Normalise(keyStage);
        if (!SefScopes.IsValid(scope))
        {
            throw new ArgumentException("Key stage is not recognised.", nameof(keyStage));
        }

        var normalisedAspect = SefAspects.Normalise(aspect);
        if (!SefAspects.IsValid(normalisedAspect))
        {
            throw new ArgumentException("Aspect is not recognised.", nameof(aspect));
        }

        var normalisedJudgement = SefJudgements.Normalise(judgement);
        if (!SefJudgements.IsValid(normalisedJudgement))
        {
            throw new ArgumentException("Judgement is not recognised.", nameof(judgement));
        }

        if (string.IsNullOrWhiteSpace(statement))
        {
            throw new ArgumentException("Statement is required.", nameof(statement));
        }

        var text = statement.Trim();
        if (text.Length > 2000)
        {
            throw new ArgumentException("Statement must be 2000 characters or fewer.", nameof(statement));
        }

        var evidence = new SefEvidence(
            Guid.CreateVersion7(),
            academicYear.Trim(),
            scope,
            normalisedAspect,
            normalisedJudgement,
            text,
            recordedByUserId);
        evidence.Raise(new SefEvidenceRecorded(evidence.Id, evidence.KeyStage, evidence.Judgement));
        return evidence;
    }
}

public static class SefScopes
{
    public const string All = "all";

    public static bool IsValid(string scope)
    {
        if (string.IsNullOrWhiteSpace(scope))
        {
            return false;
        }

        var normalised = Normalise(scope);
        return normalised == All || SecondaryKeyStages.IsValid(normalised);
    }

    public static string Normalise(string scope)
    {
        if (string.IsNullOrWhiteSpace(scope))
        {
            throw new ArgumentException("Key stage is required.", nameof(scope));
        }

        return scope.Trim().ToLowerInvariant();
    }
}

public static class SefAspects
{
    public const string Progress = "progress";

    public static readonly IReadOnlyList<string> All = [Progress];

    public static bool IsValid(string aspect) =>
        All.Contains(Normalise(aspect), StringComparer.Ordinal);

    public static string Normalise(string aspect)
    {
        if (string.IsNullOrWhiteSpace(aspect))
        {
            throw new ArgumentException("Aspect is required.", nameof(aspect));
        }

        return aspect.Trim().ToLowerInvariant();
    }
}

public static class SefJudgements
{
    public const string Strength = "strength";
    public const string AreaForDevelopment = "area_for_development";

    public static readonly IReadOnlyList<string> All = [Strength, AreaForDevelopment];

    public static bool IsValid(string judgement) =>
        All.Contains(Normalise(judgement), StringComparer.Ordinal);

    public static string Normalise(string judgement)
    {
        if (string.IsNullOrWhiteSpace(judgement))
        {
            throw new ArgumentException("Judgement is required.", nameof(judgement));
        }

        var trimmed = judgement.Trim().ToLowerInvariant().Replace(" ", "_").Replace("-", "_");
        return trimmed switch
        {
            "areafordevelopment" or "development" => AreaForDevelopment,
            _ => trimmed
        };
    }
}

public sealed record SefEvidenceRecorded(Guid SefEvidenceId, string KeyStage, string Judgement) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
