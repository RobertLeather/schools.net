namespace SchoolsNet.Domain.Progress;

/// <summary>SECND-02: in-year checkpoints. Autumn, spring, and summer.</summary>
public static class ProgressCheckpoints
{
    public const string Autumn = "autumn";
    public const string Spring = "spring";
    public const string Summer = "summer";

    public static readonly IReadOnlyList<string> All = [Autumn, Spring, Summer];

    public static bool IsValid(string checkpoint) =>
        All.Contains(Normalise(checkpoint), StringComparer.Ordinal);

    public static string Normalise(string checkpoint)
    {
        if (string.IsNullOrWhiteSpace(checkpoint))
        {
            throw new ArgumentException("Checkpoint is required.", nameof(checkpoint));
        }

        return checkpoint.Trim().ToLowerInvariant();
    }
}
