using System.Windows;
using System.Windows.Threading;

namespace Automation.Velopack.Wpf;

/// <summary>
/// Bridges <see cref="VelopackBootstrapper.StartupAsync"/>'s progress callback to a
/// <see cref="DownloadProgressWindow"/>. The window opens on the first report, so an up-to-date
/// start never shows it.
/// </summary>
/// <example>
/// <code>
/// private async void Application_Startup(object sender, StartupEventArgs e)
/// {
///     VelopackApp.Build().Run();
///
///     // No window is open during the check, and the progress window closes before
///     // MainWindow opens: keep WPF from shutting down in between.
///     ShutdownMode = ShutdownMode.OnExplicitShutdown;
///
///     var progress = new DownloadProgressReporter("My App");
///     await VelopackBootstrapper.StartupAsync("MyApp", e.Args, progress.Report);
///     await progress.FinishAsync();
///
///     MainWindow = new MainWindow();
///     MainWindow.Show();
///     ShutdownMode = ShutdownMode.OnMainWindowClose;
/// }
/// </code>
/// </example>
public sealed class DownloadProgressReporter
{
    private readonly string _applicationTitle;
    private readonly Dispatcher _dispatcher;
    private DownloadProgressWindow? _window;

    /// <param name="applicationTitle">Shown in the window title as "Updating {title}".</param>
    /// <param name="dispatcher">The UI dispatcher; defaults to the current application's.</param>
    public DownloadProgressReporter(string applicationTitle, Dispatcher? dispatcher = null)
    {
        _applicationTitle = applicationTitle;
        _dispatcher = dispatcher
            ?? Application.Current?.Dispatcher
            ?? throw new InvalidOperationException(
                "No WPF Application is running: create the reporter from the application's startup, or pass a dispatcher.");
    }

    /// <summary>
    /// Pass as the progress callback. Safe to call from any thread: the value is queued to the
    /// UI thread, opening the window on the first one.
    /// </summary>
    public void Report(int value)
    {
        _dispatcher.InvokeAsync(() =>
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
        return _dispatcher.InvokeAsync(() =>
        {
            _window?.Finish();
            _window = null;
        }).Task;
    }
}
