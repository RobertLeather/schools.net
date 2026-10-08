using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Transfers;

public sealed class CtfExport : AggregateRoot
{
    public string FileName { get; private set; } = null!;
    public string Xml { get; private set; } = null!;
    public string PupilIdsCsv { get; private set; } = null!;
    public int PupilCount { get; private set; }
    public Guid GeneratedByUserId { get; private set; }
    public DateTimeOffset GeneratedAt { get; private set; }

    private CtfExport()
    {
    }

    private CtfExport(
        Guid id,
        string fileName,
        string xml,
        string pupilIdsCsv,
        int pupilCount,
        Guid generatedByUserId) : base(id)
    {
        FileName = fileName;
        Xml = xml;
        PupilIdsCsv = pupilIdsCsv;
        PupilCount = pupilCount;
        GeneratedByUserId = generatedByUserId;
        GeneratedAt = DateTimeOffset.UtcNow;
    }

    public static CtfExport Create(
        IReadOnlyCollection<Guid> pupilIds,
        string xml,
        Guid generatedByUserId)
    {
        ArgumentNullException.ThrowIfNull(pupilIds);
        if (pupilIds.Count == 0)
        {
            throw new ArgumentException("Select at least one pupil for CTF export.", nameof(pupilIds));
        }

        if (string.IsNullOrWhiteSpace(xml))
        {
            throw new ArgumentException("CTF XML is required.", nameof(xml));
        }

        if (generatedByUserId == Guid.Empty)
        {
            throw new ArgumentException("Generated-by user id is required.", nameof(generatedByUserId));
        }

        var stamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss");
        return new CtfExport(
            Guid.CreateVersion7(),
            $"CTF_{stamp}.xml",
            xml,
            string.Join(',', pupilIds),
            pupilIds.Count,
            generatedByUserId);
    }

    public IReadOnlyList<Guid> PupilIds =>
        PupilIdsCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Guid.Parse)
            .ToList();
}
