using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Transfers;

namespace SchoolsNet.Domain.Tests.Transfers;

public sealed class CtfDocumentTests
{
    [Fact]
    public void Generate_and_parse_round_trips_pupil_identity()
    {
        var xml = CtfDocument.Generate(
            new CtfSchoolHeader("Oak Primary", "100001", "999/2001", "2026/2027"),
            [
                new CtfPupilRecord(
                    "A123456789012",
                    "Alice",
                    "Oakley",
                    new DateOnly(2016, 3, 4),
                    "Y3",
                    "3A",
                    "active",
                    "fsm",
                    "sen_support")
            ]);

        var parsed = CtfDocument.Parse(xml);
        var pupil = Assert.Single(parsed);
        Assert.Equal("A123456789012", pupil.Upn);
        Assert.Equal("Alice", pupil.GivenName);
        Assert.Equal("Oakley", pupil.FamilyName);
        Assert.Equal(new DateOnly(2016, 3, 4), pupil.DateOfBirth);
        Assert.Contains("CTfile", xml, StringComparison.Ordinal);
        Assert.Contains("100001", xml, StringComparison.Ordinal);
    }

    [Fact]
    public void Matcher_flags_identity_conflict_on_name_change()
    {
        var existing = Pupil.Create(
            PersonName.Create("Alice", "Oakley"),
            dateOfBirth: new DateOnly(2016, 3, 4),
            upn: "A123456789012");
        var incoming = new CtfPupilRecord(
            "A123456789012",
            "Alicia",
            "Oakley",
            new DateOnly(2016, 3, 4),
            "Y3",
            "3A",
            "active",
            null,
            null);

        var match = CtfMatcher.FindExisting(incoming, [existing]);
        Assert.Same(existing, match);
        Assert.True(CtfMatcher.HasIdentityConflict(existing, incoming));
    }

    [Fact]
    public void Import_records_pending_conflicts()
    {
        var xml = CtfDocument.Generate(
            new CtfSchoolHeader("River Secondary", "100002", "999/4001", "2026/2027"),
            [new CtfPupilRecord("B987654321001", "Maya", "Riverton", new DateOnly(2011, 2, 21), "Y10", "10B", "active", null, null)]);
        var import = CtfImport.Start("inbound.xml", xml, Guid.CreateVersion7());
        import.AddConflict(CtfConflict.Create(
            import.Id,
            Guid.CreateVersion7(),
            CtfDocument.Parse(xml)[0],
            "Name differs from existing pupil with this UPN."));
        import.RecordCounts(created: 0, updated: 0, skipped: 0);

        Assert.Equal(CtfImportStatuses.CompletedWithConflicts, import.Status);
        Assert.Equal(CtfConflictResolutions.Pending, Assert.Single(import.Conflicts).Resolution);
    }

    [Fact]
    public void Parse_rejects_empty_pupil_data()
    {
        var xml = """
            <CTfile><Header><DocumentName>Common Transfer File</DocumentName></Header><CTFpupilData /></CTfile>
            """;

        var ex = Assert.Throws<ArgumentException>(() => CtfDocument.Parse(xml));
        Assert.Equal("xml", ex.ParamName);
    }
}
