using Avalonia.Threading;

namespace Automation.Velopack.Avalonia;

/// <summary>
/// Bridges <see cref="VelopackBootstrapper.StartupAsync"/>'s progress callback to a
/// <see cref="DownloadProgressWindow"/>. The window opens on the first report, so an up-to-date
/// start never shows it.
/// </summary>
/// <example>
/// Run the check from the Avalonia app rather than from <c>Program.Main</c>, so the window has a
/// UI thread to draw on. <c>VelopackApp.Build().Run()</c> stays first thing in <c>Main</c>.
/// <code>
/// public override async void OnFrameworkInitializationCompleted()
/// {
///     if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
///     {
///         // No window is open during the check, and the progress window closes before
///         // MainWindow opens: keep Avalonia from shutting down in between.
///         desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
///
///         var progress = new DownloadProgressReporter("My App");
///         await VelopackBootstrapper.StartupAsync("MyApp", desktop.Args, progress.Report);
///         await progress.FinishAsync();
///
///         desktop.MainWindow = new MainWindow();
///         desktop.MainWindow.Show();
///         desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
///     }
///
///     base.OnFrameworkInitializationCompleted();
/// }
/// </code>
/// </example>
public sealed class DownloadProgressReporter
{
    private readonly string _applicationTitle;
    private DownloadProgressWindow? _window;

    /// <param name="applicationTitle">Shown in the window title as "Updating {title}".</param>
    public DownloadProgressReporter(string applicationTitle)
    {
        _applicationTitle = applicationTitle;
    }

    /// <summary>
    /// Pass as the progress callback. Safe to call from any thread: the value is queued to the
    /// UI thread, opening the window on the first one.
    /// </summary>
    public void Report(int value)
    {
        Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (_window == null)
            {
                _window = new DownloadProgressWindow(_applicationTitle);
                _window.Show();
            }

            _window.Report(value);
        });
    }

    /// <summary>
    /// Closes the window if it was opened. Await after the update check returns: it is reached
    /// when there was no update, the check was skipped, or the update failed. Queued behind any
    /// reports still pending, so a late one cannot reopen the window.
    /// </summary>
    public Task FinishAsync()
    {
        return Dispatcher.UIThread.InvokeAsync(() =>
        {
            _window?.Finish();
            _window = null;
        }).GetTask();
    }
}
