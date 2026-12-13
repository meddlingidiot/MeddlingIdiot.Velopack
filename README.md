# MeddlingIdiot.Velopack

A reusable Velopack bootstrapper library that provides automated update management with flexible channel configuration for .NET applications.

## Overview

This library simplifies integrating Velopack updates into your .NET applications by providing:

- Automatic update checking and installation
- Flexible channel configuration (Stable, Prerelease, Beta, etc.)
- Multiple configuration methods: environment variables, command-line arguments, or marker files
- Support for both global and application-specific channel settings

## Getting Started

### Installation

Add a reference to the `MeddlingIdiot.Velopack` project in your application:

```xml
<ItemGroup>
  <ProjectReference Include="..\MeddlingIdiot.Velopack\Automation.Velopack.csproj" />
</ItemGroup>
```

### Basic Usage

In your application's startup code:

```csharp
using Automation.Velopack;

// Call this early in your application startup
Velopack.Build().Run();
VelopackBootstrapper.Startup("YourAppName");
```

### Showing Download Progress

`Startup` blocks the thread it runs on, so a window opened from the UI thread cannot draw
while an update downloads. UI apps await `StartupAsync` instead and hand its progress
callback to a `DownloadProgressReporter`, which opens a `DownloadProgressWindow` only when an
update is actually being downloaded. The windows come in their own packages, so the core
package never brings a UI framework into an app:

| Package | Namespace | Targets |
|---|---|---|
| `MeddlingIdiot.Velopack.Wpf` | `Automation.Velopack.Wpf` | `net10.0-windows`, `net11.0-windows` |
| `MeddlingIdiot.Velopack.Avalonia` | `Automation.Velopack.Avalonia` | `net10.0`, `net11.0` (Avalonia 12.1.6 or later) |

Each depends on `MeddlingIdiot.Velopack` at the same version.

The progress callback receives `VelopackBootstrapper.DownloadStarting` (-1) once an update is
found, 0-100 as it downloads, then `VelopackBootstrapper.DownloadFinished` (101) just before it
is applied and the app restarts. `StartupAsync` returns false when the check or download
failed; start the app as installed either way.

#### WPF

```csharp
using Automation.Velopack;
using Automation.Velopack.Wpf;

private async void Application_Startup(object sender, StartupEventArgs e)
{
    VelopackApp.Build().Run();

    // No window is open during the check, and the progress window closes before
    // MainWindow opens: keep WPF from shutting down in between.
    ShutdownMode = ShutdownMode.OnExplicitShutdown;

    var progress = new DownloadProgressReporter("Your App");
    await VelopackBootstrapper.StartupAsync("YourAppName", e.Args, progress.Report);
    await progress.FinishAsync();

    MainWindow = new MainWindow();
    MainWindow.Show();
    ShutdownMode = ShutdownMode.OnMainWindowClose;
}
```

#### Avalonia

Run the check from the app, not from `Program.Main`, so the window has a UI thread to draw on.
`VelopackApp.Build().Run()` stays first thing in `Main`.

```csharp
using Automation.Velopack;
using Automation.Velopack.Avalonia;

public override async void OnFrameworkInitializationCompleted()
{
    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
    {
        // Same reason as WPF: no window is open between the check and MainWindow.
        desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var progress = new DownloadProgressReporter("Your App");
        await VelopackBootstrapper.StartupAsync("YourAppName", desktop.Args, progress.Report);
        await progress.FinishAsync();

        desktop.MainWindow = new MainWindow();
        desktop.MainWindow.Show();
        desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
    }

    base.OnFrameworkInitializationCompleted();
}
```

## Channel Configuration

The library resolves update channels in the following priority order:

1. **Environment Variable** - `VELOPACK_CHANNEL` (highest priority)
2. **Command Line Argument** - `--channel=ChannelName`
3. **Global Channel File** - `%LOCALAPPDATA%\Automation\.channel`
4. **Application Channel File** - `%LOCALAPPDATA%\YourAppName\.channel`
5. **Default** - "Stable" (lowest priority)

### Creating Channel Files

Use the `CreateChannelFile` method to create channel marker files programmatically:

```csharp
// Create a global channel file (affects all apps using this library)
VelopackBootstrapper.CreateChannelFile(ChannelScope.Global, "YourAppName", "Prerelease");

// Create an application-specific channel file
VelopackBootstrapper.CreateChannelFile(ChannelScope.Application, "YourAppName", "Beta");
```

### Command Line Usage

Users can specify a channel via command line:

```bash
YourApp.exe --channel=Prerelease
```

### Environment Variable Usage

Set the environment variable for CI/CD or testing:

```bash
set VELOPACK_CHANNEL=Development
YourApp.exe
```

## Channel Scope

- **Global** (`ChannelScope.Global`): Stored in `%LOCALAPPDATA%\Automation\.channel` - affects all applications using this library
- **Application** (`ChannelScope.Application`): Stored in `%LOCALAPPDATA%\YourAppName\.channel` - specific to one application

## Build and Test

Build the solution:

```bash
dotnet build
```

Run the unit tests:

```bash
dotnet test
```

The test project includes comprehensive tests for:
- Channel resolution logic
- Channel file creation (global and application-scoped)
- Priority ordering of configuration sources

## Requirements

- .NET 10.0 or higher (`net10.0-windows` or higher for the WPF download window, Avalonia 12.1.6 or higher for the Avalonia one)
- Velopack NuGet package

## Project Structure

- **MeddlingIdiot.Velopack** - Main library project
- **Automation.Velopack.Wpf** - WPF download progress window (`MeddlingIdiot.Velopack.Wpf`)
- **Automation.Velopack.Avalonia** - Avalonia download progress window (`MeddlingIdiot.Velopack.Avalonia`)
- **Automation.Velopack.UnitTests** - xUnit test project

## License

[Specify your license here]
