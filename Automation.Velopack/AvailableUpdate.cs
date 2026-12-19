using Velopack;

namespace Automation.Velopack;

/// <summary>
/// An update that <see cref="VelopackBootstrapper.CheckForUpdateAsync"/> found and has not yet
/// downloaded or applied. Hand it back to <see cref="VelopackBootstrapper.DownloadUpdateAsync"/>
/// and <see cref="VelopackBootstrapper.ApplyUpdateOnExit"/> when the user asks for it.
/// </summary>
public sealed class AvailableUpdate
{
    internal AvailableUpdate(UpdateManager manager, UpdateInfo info, IReadOnlyList<ReleaseNote> releases)
    {
        Manager = manager;
        Info = info;
        Releases = releases;
    }

    internal UpdateManager Manager { get; }

    internal UpdateInfo Info { get; }

    /// <summary>The version the update installs, e.g. <c>1.4.2</c>.</summary>
    public string Version => Info.TargetFullRelease.Version.ToString();

    /// <summary>The version running now, or null when Velopack could not tell.</summary>
    public string? CurrentVersion => Manager.CurrentVersion?.ToString();

    /// <summary>
    /// What each release between the running version and <see cref="Version"/> changed, newest
    /// first. Empty when the releases were published without notes.
    /// </summary>
    public IReadOnlyList<ReleaseNote> Releases { get; }

    /// <summary>True once <see cref="VelopackBootstrapper.DownloadUpdateAsync"/> has finished.</summary>
    public bool IsDownloaded { get; internal set; }
}

/// <summary>One release's notes, as Markdown, from the release feed.</summary>
public sealed record ReleaseNote(string Version, string NotesMarkdown);
