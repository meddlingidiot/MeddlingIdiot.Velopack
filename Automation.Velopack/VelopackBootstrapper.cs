using System.Runtime.CompilerServices;
using Velopack;
using Velopack.Sources;

[assembly: InternalsVisibleTo("Automation.Velopack.UnitTests")]

namespace Automation.Velopack;

public static class VelopackBootstrapper
{
    internal static readonly string SharedDeptFolder = "Automation";

    /// <summary>
    /// The folder holding the global and per-application channel and pin files.
    /// </summary>
    /// <remarks>
    /// Settable so the tests can point it at a throwaway folder. Left at %LOCALAPPDATA% they
    /// read, overwrite and delete the real opt-in files every installed app on the machine
    /// relies on.
    /// </remarks>
    internal static string SettingsRoot { get; set; } =
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    /// <summary>Where <see cref="Log"/> appends. Settable for the same reason as <see cref="SettingsRoot"/>.</summary>
    internal static string LogFolder { get; set; } = "C:\\Temp";

    internal static string ResolveChannel(string appName)
    {
        // 1) Env var override (CI/testing friendly)
        var env = Environment.GetEnvironmentVariable("VELOPACK_CHANNEL");
        Log(appName,$"ENV VELOPACK_CHANNEL: {env}");
        if (!string.IsNullOrWhiteSpace(env)) return env;

        // 2) Command line (allow a shortcut like: MyApp.exe --channel=Prerelease)
        var args = Environment.GetCommandLineArgs().Skip(1);
        foreach (var arg in args)
        {
            if (arg.StartsWith("--channel=", StringComparison.OrdinalIgnoreCase))
            {
                Log(appName,$"Command line arg channel: {arg}");
                return arg.Split('=')[1];
            }
        }

        // 3) Marker file (user opt-in): %LOCALAPPDATA%\YourApp\.channel (contents: Stable/Prerelease).
        var globalChannelFile = Path.Combine(SettingsRoot,
            SharedDeptFolder, ".channel");
        if (File.Exists(globalChannelFile))
        {
            var ch = File.ReadAllText(globalChannelFile).Trim();
            Log(appName,$"Global channel file: {globalChannelFile}, content: {ch}");
            if (!string.IsNullOrEmpty(ch)) return ch;
        }

        // 4) Marker file (user opt-in): %LOCALAPPDATA%\YourApp\.channel (contents: Stable/Prerelease)
        var applicationChannelFile = Path.Combine(SettingsRoot,
            appName, ".channel");
        if (File.Exists(applicationChannelFile))
        {
            var ch = File.ReadAllText(applicationChannelFile).Trim();
            Log(appName,$"Application channel file: {applicationChannelFile}, content: {ch}");
            if (!string.IsNullOrEmpty(ch)) return ch;
        }

        // default
        return "Stable";
    }

    /// <summary>
    /// Where MeddlingIdiot applications publish their releases, and therefore where they must
    /// look for updates.
    /// </summary>
    /// <remarks>
    /// Replaced AFTR's staftrinstallers, which this package pointed at from the Nuke-era
    /// default. Every MeddlingIdiot build overrides the *upload* target
    /// (IHasVelopack.AzureBlobAccount) but nothing overrode the runtime check, so applications
    /// uploaded to one container and asked another for updates -- answering 404 forever, and
    /// only visible once an update was actually published.
    ///
    /// No SAS: the container's blob access level is set to anonymous read ("Blob") in Azure,
    /// so this is a plain public URL with no embedded credential. This is compiled into every
    /// shipped app and published in this package on nuget.org, so anything other than
    /// anonymous read here would be a real leak, not just a visible one -- anonymous access
    /// also can't write or delete by construction, and there's nothing to rotate or expire.
    /// </remarks>
    private const string DefaultSourceUrl =
        "https://meddlingidiotinstallers.blob.core.windows.net/installers/";

    /// <summary>
    /// Where to look for updates, in order of precedence: the VELOPACK_SOURCE_URL environment
    /// variable, then whatever the caller passed, then the MeddlingIdiot feed.
    /// </summary>
    /// <remarks>
    /// The environment variable comes first deliberately. An application shipped pointing at
    /// the wrong container cannot update itself to a build that points at the right one, so
    /// without an override outside the binary the only fix is a reinstall.
    /// </remarks>
    internal static string ResolveSourceUrl(string? explicitUrl)
    {
        var fromEnvironment = Environment.GetEnvironmentVariable("VELOPACK_SOURCE_URL");
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return fromEnvironment;
        }

        return string.IsNullOrWhiteSpace(explicitUrl) ? DefaultSourceUrl : explicitUrl!;
    }

    /// <summary>
    /// Sent to the progress callback once an update has been found, before any of it is
    /// downloaded. Show a download window on this value: it is never sent when the application
    /// is already up to date.
    /// </summary>
    public const int DownloadStarting = -1;

    /// <summary>
    /// Sent to the progress callback when the download is complete, just before the update is
    /// applied. Applying ends the process (it restarts the application), so treat this as
    /// "installing", not as "done".
    /// </summary>
    public const int DownloadFinished = 101;

    /// <summary>
    /// Checks for an update and, when there is one, downloads and applies it, which restarts the
    /// application. Blocks the calling thread until the check (and download) is done, so a window
    /// cannot draw while it runs on the UI thread: to show download progress, use
    /// <see cref="StartupAsync"/>.
    /// </summary>
    /// <param name="progress">
    /// Called with <see cref="DownloadStarting"/>, then 0-100 as the update downloads, then
    /// <see cref="DownloadFinished"/>. Only called when there is an update. Called on a
    /// background thread.
    /// </param>
    /// <param name="sourceUrl">
    /// Overrides the feed for an application that does not publish to the MeddlingIdiot
    /// container. Rarely needed: the default now matches where the builds actually upload.
    /// </param>
    public static void Startup(
        string applicationName,
        string[]? args = null,
        Action<int>? progress = null,
        string? sourceUrl = null)
    {
        // This does not work from here. must be called directly from startup.
        //VelopackApp.Build().Run();
        StartupAsync(applicationName, args, progress, sourceUrl).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Does what <see cref="Startup"/> does without blocking the calling thread, so a UI
    /// application can await it from its startup handler and keep a download progress window
    /// drawing. Returns false when the update check or download failed; the application should
    /// start as installed either way.
    /// </summary>
    /// <param name="progress">
    /// Called with <see cref="DownloadStarting"/>, then 0-100 as the update downloads, then
    /// <see cref="DownloadFinished"/>. Only called when there is an update. Called on a
    /// background thread, so a window must marshal to its UI thread. The
    /// <c>DownloadProgressReporter</c> in MeddlingIdiot.Velopack.Wpf and
    /// MeddlingIdiot.Velopack.Avalonia does that for you.
    /// </param>
    /// <param name="sourceUrl">See <see cref="Startup"/>.</param>
    public static async Task<bool> StartupAsync(
        string applicationName,
        string[]? args = null,
        Action<int>? progress = null,
        string? sourceUrl = null)
    {
        var arguments = args ?? Environment.GetCommandLineArgs().Skip(1).ToArray();

        // Task.Run so none of the check runs on the caller's thread: a UI thread awaiting this keeps drawing.
        return await Task.Run(() => CheckAndApplyUpdatesAsync(applicationName, arguments, progress, sourceUrl))
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Checks for, downloads and applies an update. Applying ends the process, as it restarts
    /// the application. Returns false when the update failed.
    /// </summary>
    private static async Task<bool> CheckAndApplyUpdatesAsync(
        string applicationName,
        string[] args,
        Action<int>? progress,
        string? sourceUrl)
    {
        string logStep = "Application.Startup() begin";
        try
        {
            // Check for --skip-update flag
            if (args.Any(a => a.Equals("--skip-update", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            // Check if version is pinned
            if (IsVersionPinned(applicationName))
            {
                return true;
            }

            logStep = "Create Instance UpdateManager()";
            var (mgr, _, _) = CreateUpdateManager(applicationName, sourceUrl);

            // check for new version
            logStep = "Check for new version";
            var newVersion = await mgr.CheckForUpdatesAsync().ConfigureAwait(false);
            logStep = $"newVersion = {newVersion}";

            Log(applicationName,logStep);

            if (newVersion != null)
            {
                // download new version
                logStep = "Download Updates...";
                Log(applicationName,logStep);

                // DownloadStarting (-1) before the download and DownloadFinished (101) after it bracket Velopack's 0-100.
                Report(applicationName, progress, DownloadStarting);
                await mgr.DownloadUpdatesAsync(
                    newVersion,
                    p => Report(applicationName, progress, p))
                    .ConfigureAwait(false);
                Report(applicationName, progress, DownloadFinished);

                // install new version and restart app
                logStep = "Apply Updates and Restart...";
                Log(applicationName,logStep);
                var restartArgs = args.Where(a => !a.Equals("--skip-update", StringComparison.OrdinalIgnoreCase)).ToArray();
                mgr.ApplyUpdatesAndRestart(newVersion, restartArgs);
            }

            return true;
        }
        catch (Exception ex)
        {
            Log(applicationName,$"Step: {logStep} Exception: {ex.Message} {Environment.NewLine} StackTrace: {ex.StackTrace}");
            return false;
        }
    }

    /// <summary>
    /// The update manager both the startup update and the background check use, so the two can
    /// never disagree about where to look or which channel to follow.
    /// </summary>
    private static (UpdateManager Manager, IUpdateSource Source, string Channel) CreateUpdateManager(
        string applicationName,
        string? sourceUrl)
    {
        var channel = ResolveChannel(applicationName); // "Stable" or "Prerelease"
        var resolvedUrl = ResolveSourceUrl(sourceUrl);
        var source = new SimpleWebSource(resolvedUrl);
        var options = new UpdateOptions
        {
            ExplicitChannel = $"{applicationName}-{channel}-win"
        };
        Log(applicationName, $"Source URL: {resolvedUrl} Channel: {options.ExplicitChannel}");
        return (new UpdateManager(source, options), source, options.ExplicitChannel);
    }

    /// <summary>
    /// Looks for an update without downloading or applying it, for an application that has been
    /// running a while and wants to offer the update rather than impose it. Follows the same
    /// channel, pin and source rules as <see cref="StartupAsync"/>.
    /// </summary>
    /// <returns>
    /// The update, or null when there is none, the version is pinned, the application is not
    /// an installed Velopack app (a debug run, say), or the check failed. A failure is logged,
    /// not thrown: a background check has nobody to tell, and the next one may well work.
    /// </returns>
    public static Task<AvailableUpdate?> CheckForUpdateAsync(
        string applicationName,
        string? sourceUrl = null,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(async () =>
        {
            var logStep = "Background update check begin";
            try
            {
                if (IsVersionPinned(applicationName))
                {
                    return null;
                }

                var (mgr, source, channel) = CreateUpdateManager(applicationName, sourceUrl);
                if (!mgr.IsInstalled)
                {
                    Log(applicationName, "Background update check skipped: not an installed application");
                    return null;
                }

                logStep = "Check for new version";
                var info = await mgr.CheckForUpdatesAsync().ConfigureAwait(false);
                Log(applicationName, $"Background check: newVersion = {info?.TargetFullRelease.Version}");
                if (info == null)
                {
                    return null;
                }

                cancellationToken.ThrowIfCancellationRequested();

                logStep = "Read release notes";
                var releases = await ReadReleaseNotesAsync(applicationName, mgr, source, channel, info)
                    .ConfigureAwait(false);

                return new AvailableUpdate(mgr, info, releases);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return null;
            }
            catch (Exception ex)
            {
                Log(applicationName, $"Step: {logStep} Exception: {ex.Message} {Environment.NewLine} StackTrace: {ex.StackTrace}");
                return null;
            }
        }, cancellationToken);
    }

    /// <summary>
    /// The notes of every release between the running version and the update, read from the
    /// release feed. The update itself only carries its own release's notes, and an app a few
    /// releases behind should hear about all of them.
    /// </summary>
    private static async Task<IReadOnlyList<ReleaseNote>> ReadReleaseNotesAsync(
        string applicationName,
        UpdateManager mgr,
        IUpdateSource source,
        string channel,
        UpdateInfo info)
    {
        try
        {
            var feed = await source.GetReleaseFeed(new SilentVelopackLogger(), mgr.AppId, channel)
                .ConfigureAwait(false);
            return SelectReleaseNotes(feed.Assets, mgr.CurrentVersion, info.TargetFullRelease.Version);
        }
        catch (Exception ex)
        {
            // The update is still worth offering; it just says less about itself.
            Log(applicationName, $"Could not read the release feed for notes: {ex.Message}");
            return SelectReleaseNotes([info.TargetFullRelease], mgr.CurrentVersion, info.TargetFullRelease.Version);
        }
    }

    /// <summary>
    /// The notes of each full release newer than <paramref name="current"/> and no newer than
    /// <paramref name="target"/>, newest first. Releases without notes are left out.
    /// </summary>
    internal static IReadOnlyList<ReleaseNote> SelectReleaseNotes(
        IEnumerable<VelopackAsset> assets,
        SemanticVersion? current,
        SemanticVersion target)
    {
        return assets
            .Where(a => a.Type == VelopackAssetType.Full)
            .Where(a => a.Version != null && a.Version <= target && (current == null || a.Version > current))
            .Where(a => !string.IsNullOrWhiteSpace(a.NotesMarkdown))
            .GroupBy(a => a.Version.ToString())
            .Select(g => g.First())
            .OrderByDescending(a => a.Version)
            .Select(a => new ReleaseNote(a.Version.ToString(), a.NotesMarkdown.Trim()))
            .ToList();
    }

    /// <summary>
    /// Downloads an update found by <see cref="CheckForUpdateAsync"/>, ready for
    /// <see cref="ApplyUpdateOnExit"/>. Unlike the startup update, this throws on failure: the
    /// user asked for it and is waiting on the answer.
    /// </summary>
    /// <param name="progress">
    /// Called with <see cref="DownloadStarting"/>, then 0-100, then <see cref="DownloadFinished"/>,
    /// on a background thread: the same sequence as <see cref="StartupAsync"/>, so the same
    /// <c>DownloadProgressReporter</c> works for both.
    /// </param>
    public static Task DownloadUpdateAsync(
        AvailableUpdate update,
        Action<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var applicationName = update.Manager.AppId ?? "Velopack";
        return Task.Run(async () =>
        {
            Report(applicationName, progress, DownloadStarting);
            await update.Manager.DownloadUpdatesAsync(
                    update.Info,
                    p => Report(applicationName, progress, p),
                    cancellationToken)
                .ConfigureAwait(false);
            update.IsDownloaded = true;
            Report(applicationName, progress, DownloadFinished);
        }, cancellationToken);
    }

    /// <summary>
    /// Starts Velopack's updater, which waits for this process to exit, applies the downloaded
    /// update and starts the application again. The caller must then shut down - promptly, as
    /// the updater gives up after a minute. Unlike <see cref="StartupAsync"/> this does not end
    /// the process itself, so an application that has been running a while can close its
    /// windows and stop its services on the way out.
    /// </summary>
    public static void ApplyUpdateOnExit(AvailableUpdate update, string[]? restartArgs = null)
    {
        if (!update.IsDownloaded)
            throw new InvalidOperationException("Download the update with DownloadUpdateAsync before applying it.");

        update.Manager.WaitExitThenApplyUpdates(update.Info.TargetFullRelease, silent: false, restart: true,
            restartArgs ?? []);
    }

    /// <summary>Velopack wants a logger for the feed read; the bootstrapper keeps its own log.</summary>
    private sealed class SilentVelopackLogger : global::Velopack.Logging.IVelopackLogger
    {
        public void Log(global::Velopack.Logging.VelopackLogLevel logLevel, string? message, Exception? exception)
        {
        }
    }

    /// <summary>
    /// Passes a value to the caller's progress callback. A callback that throws (a closed
    /// window, say) must not stop the update, so its exception is logged and dropped.
    /// </summary>
    internal static void Report(string applicationName, Action<int>? progress, int value)
    {
        if (progress == null)
            return;
        try
        {
            progress(value);
        }
        catch (Exception ex)
        {
            Log(applicationName, $"Progress callback threw at {value}: {ex.Message}");
        }
    }

    private static void Log(string applicationName, string message)
    {
        try
        {
            if (!Directory.Exists(LogFolder))
            {
                Directory.CreateDirectory(LogFolder);
            }

            File.AppendAllText(Path.Combine(LogFolder, $"{applicationName}-Log.txt"), $"{message}\r\n");
        }
        catch
        {
            // Intentionally left blank.
        }

        Console.WriteLine(message);
    }

    public static void DeleteChannelFile(ChannelScope scope, string? appName = null)
    {
        appName ??= string.Empty;
        var pathScope = scope == ChannelScope.Global ? SharedDeptFolder : appName;
        var channelFile = Path.Combine(SettingsRoot,
            pathScope, ".channel");
        if (File.Exists(channelFile)) File.Delete(channelFile);
    }

 
    public static bool CreateChannelFile(ChannelScope scope, string appName, string channel = "Prerelease")
    {
        if (channel != "Stable" && channel != "Prerelease")
            throw new ArgumentException("Channel must be either 'Stable' or 'Prerelease'.", nameof(channel));

        var pathScope = scope == ChannelScope.Global ? SharedDeptFolder : appName;
        var channelFile = Path.Combine(SettingsRoot,
            pathScope, ".channel");
        var containingFolder = Path.GetDirectoryName(channelFile);
        if (containingFolder == null)
            return false;

        if (!Directory.Exists(containingFolder))
            Directory.CreateDirectory(containingFolder);
        if (File.Exists(channelFile)) File.Delete(channelFile);
        File.WriteAllText(channelFile, channel);
        return true;
    }

    public static string? ReadChannelFile(ChannelScope scope, string appName)
    {
        var pathScope = scope == ChannelScope.Global ? SharedDeptFolder : appName;
        var channelFile = Path.Combine(SettingsRoot,
            pathScope, ".channel");

        if (File.Exists(channelFile))
        {
            var ch = File.ReadAllText(channelFile).Trim();
            if (!string.IsNullOrEmpty(ch)) return ch;
        }

        return null;
    }

    public static bool IsVersionPinned(string appName)
    {
        // Check application-level pin file first
        var applicationPinFile = Path.Combine(SettingsRoot,
            appName, ".pinned");
        if (File.Exists(applicationPinFile))
        {
            var content = File.ReadAllText(applicationPinFile).Trim();
            return content.Equals("true", StringComparison.OrdinalIgnoreCase) || content == "1";
        }

        // Check global pin file
        var globalPinFile = Path.Combine(SettingsRoot,
            SharedDeptFolder, ".pinned");
        if (File.Exists(globalPinFile))
        {
            var content = File.ReadAllText(globalPinFile).Trim();
            return content.Equals("true", StringComparison.OrdinalIgnoreCase) || content == "1";
        }

        return false;
    }

    public static bool CreatePinFile(ChannelScope scope, string appName, bool pinned = true)
    {
        var pathScope = scope == ChannelScope.Global ? SharedDeptFolder : appName;
        var pinFile = Path.Combine(SettingsRoot,
            pathScope, ".pinned");
        var containingFolder = Path.GetDirectoryName(pinFile);
        if (containingFolder == null)
            return false;

        if (!Directory.Exists(containingFolder))
            Directory.CreateDirectory(containingFolder);

        if (pinned)
        {
            File.WriteAllText(pinFile, "true");
        }
        else if (File.Exists(pinFile))
        {
            File.Delete(pinFile);
        }

        return true;
    }

    public static bool? ReadPinFile(ChannelScope scope, string appName)
    {
        var pathScope = scope == ChannelScope.Global ? SharedDeptFolder : appName;
        var pinFile = Path.Combine(SettingsRoot,
            pathScope, ".pinned");

        if (File.Exists(pinFile))
        {
            var content = File.ReadAllText(pinFile).Trim();
            return content.Equals("true", StringComparison.OrdinalIgnoreCase) || content == "1";
        }

        return null;
    }
}