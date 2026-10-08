using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Transfers;

/// <summary>XFR-02: CTF import with conflict handling and audit trail.</summary>
public sealed class CtfImport : AggregateRoot
{
    public string FileName { get; private set; } = null!;
    public string SourceXml { get; private set; } = null!;
    public string Status { get; private set; } = CtfImportStatuses.Pending;
    public int CreatedCount { get; private set; }
    public int UpdatedCount { get; private set; }
    public int SkippedCount { get; private set; }
    public Guid ImportedByUserId { get; private set; }
    public DateTimeOffset ImportedAt { get; private set; }

    private readonly List<CtfConflict> _conflicts = [];
    public IReadOnlyList<CtfConflict> Conflicts => _conflicts;

    private CtfImport()
    {
    }

    private CtfImport(
        Guid id,
        string fileName,
        string sourceXml,
        Guid importedByUserId) : base(id)
    {
        FileName = fileName;
        SourceXml = sourceXml;
        ImportedByUserId = importedByUserId;
        ImportedAt = DateTimeOffset.UtcNow;
    }

    public static CtfImport Start(string fileName, string sourceXml, Guid importedByUserId)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File name is required.", nameof(fileName));
        }

        if (string.IsNullOrWhiteSpace(sourceXml))
        {
            throw new ArgumentException("CTF XML is required.", nameof(sourceXml));
        }

        if (importedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Imported-by user id is required.", nameof(importedByUserId));
        }

        _ = CtfDocument.Parse(sourceXml);
        return new CtfImport(
            Guid.CreateVersion7(),
            fileName.Trim(),
            sourceXml,
            importedByUserId);
    }

    public void AddConflict(CtfConflict conflict)
    {
        ArgumentNullException.ThrowIfNull(conflict);
        _conflicts.Add(conflict);
    }

    public void RecordCounts(int created, int updated, int skipped)
    {
        CreatedCount = created;
        UpdatedCount = updated;
        SkippedCount = skipped;
        Status = _conflicts.Any(c => c.Resolution == CtfConflictResolutions.Pending)
            ? CtfImportStatuses.CompletedWithConflicts
            : CtfImportStatuses.Completed;
    }

    public CtfConflict ResolveConflict(Guid conflictId, string resolution, Guid userId)
    {
        var conflict = _conflicts.FirstOrDefault(c => c.Id == conflictId)
            ?? throw new InvalidOperationException("Conflict was not found.");

        conflict.Resolve(resolution, userId);
        if (_conflicts.All(c => CtfConflictResolutions.IsFinal(c.Resolution)))
        {
            Status = CtfImportStatuses.Completed;
        }

        return conflict;
    }

    public void HydrateConflicts(IEnumerable<CtfConflict> conflicts)
    {
        ArgumentNullException.ThrowIfNull(conflicts);
        _conflicts.Clear();
        _conflicts.AddRange(conflicts);
    }
}
