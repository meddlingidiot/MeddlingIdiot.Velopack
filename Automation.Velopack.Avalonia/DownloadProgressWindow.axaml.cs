using Avalonia.Controls;

namespace Automation.Velopack.Avalonia;

/// <summary>
/// Shows the progress of an application update being downloaded and installed. Understands the
/// values <see cref="VelopackBootstrapper.StartupAsync"/> sends its progress callback:
/// <see cref="VelopackBootstrapper.DownloadStarting"/>, 0-100 percent, then
/// <see cref="VelopackBootstrapper.DownloadFinished"/>. Most apps should use
/// <see cref="DownloadProgressReporter"/> rather than driving this directly.
/// </summary>
public partial class DownloadProgressWindow : Window
{
    private bool _allowClose;

    public DownloadProgressWindow() : this("the application")
    {
    }

    public DownloadProgressWindow(string applicationTitle)
    {
        InitializeComponent();
        Title = "Updating " + applicationTitle;
    }

    /// <summary>Takes a value from the bootstrapper's progress callback. Call on the UI thread.</summary>
    public void Report(int value)
    {
        switch (value)
        {
            case VelopackBootstrapper.DownloadStarting:
                Heading.Text = "Downloading an update";
                Detail.Text = "Starting…";
                Bar.IsIndeterminate = true;
                break;

            case VelopackBootstrapper.DownloadFinished:
                Heading.Text = "Installing the update";
                Detail.Text = "The application restarts when it is done.";
                Bar.IsIndeterminate = true;
                break;

            default:
                var percent = Math.Clamp(value, 0, 100);
                Bar.IsIndeterminate = false;
                Bar.Value = percent;
                Detail.Text = percent + "%";
                break;
        }
    }

    /// <summary>Closes the window; the user cannot close it while the update is under way.</summary>
    public void Finish()
    {
        _allowClose = true;
        Close();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // Closing early would not stop the download, and the app would start a moment later
        // anyway. An application or OS shutdown still gets through: refusing that one holds up
        // the whole PC.
        if (!_allowClose && e.CloseReason is WindowCloseReason.WindowClosing)
            e.Cancel = true;
        base.OnClosing(e);
    }
}
