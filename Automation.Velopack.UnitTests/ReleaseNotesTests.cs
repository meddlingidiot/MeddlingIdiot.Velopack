using Velopack;

namespace Automation.Velopack.UnitTests;

/// <summary>
/// Which releases' notes an available update shows: every full release after the running one,
/// up to and including the update, newest first.
/// </summary>
public class ReleaseNotesTests
{
    private static VelopackAsset Full(string version, string? notes) => new()
    {
        PackageId = "TestApp",
        Version = SemanticVersion.Parse(version),
        Type = VelopackAssetType.Full,
        NotesMarkdown = notes!,
    };

    [Test]
    public async Task Every_release_since_the_running_one_is_listed_newest_first()
    {
        var notes = VelopackBootstrapper.SelectReleaseNotes(
            [Full("1.0.0", "old"), Full("1.1.0", "eleven"), Full("1.2.0", "twelve")],
            SemanticVersion.Parse("1.0.0"),
            SemanticVersion.Parse("1.2.0"));

        await Assert.That(notes.Select(n => n.Version)).IsEquivalentTo(new[] { "1.2.0", "1.1.0" });
        await Assert.That(notes[0].NotesMarkdown).IsEqualTo("twelve");
    }

    [Test]
    public async Task Releases_past_the_update_deltas_and_empty_notes_are_left_out()
    {
        var delta = Full("1.1.0", "delta");
        delta.Type = VelopackAssetType.Delta;

        var notes = VelopackBootstrapper.SelectReleaseNotes(
            [delta, Full("1.1.0", "  "), Full("1.2.0", "twelve"), Full("1.3.0", "too new")],
            SemanticVersion.Parse("1.0.0"),
            SemanticVersion.Parse("1.2.0"));

        await Assert.That(notes.Select(n => n.Version)).IsEquivalentTo(new[] { "1.2.0" });
    }

    [Test]
    public async Task An_unknown_running_version_takes_everything_up_to_the_update()
    {
        var notes = VelopackBootstrapper.SelectReleaseNotes(
            [Full("1.0.0", "ten"), Full("1.1.0", "eleven")],
            current: null,
            SemanticVersion.Parse("1.1.0"));

        await Assert.That(notes.Count).IsEqualTo(2);
    }
}
