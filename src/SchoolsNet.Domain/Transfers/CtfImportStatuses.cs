namespace SchoolsNet.Domain.Transfers;

public static class CtfImportStatuses
{
    public const string Pending = "pending";
    public const string Completed = "completed";
    public const string CompletedWithConflicts = "completed_with_conflicts";
}

public static class CtfConflictResolutions
{
    public const string Pending = "pending";
    public const string Skip = "skip";
    public const string Overwrite = "overwrite";

    public static bool IsFinal(string resolution) =>
        resolution is Skip or Overwrite;
}
