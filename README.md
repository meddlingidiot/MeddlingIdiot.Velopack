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

### Showing Download Progress (WPF)

`Startup` blocks the thread it runs on, so a window opened from the UI thread cannot draw
while an update downloads. WPF apps await `StartupAsync` instead and hand its progress
callback to a `DownloadProgressReporter`, which opens a `DownloadProgressWindow` only when an
update is actually being downloaded:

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

The progress callback receives `VelopackBootstrapper.DownloadStarting` (-1) once an update is
found, 0-100 as it downloads, then `VelopackBootstrapper.DownloadFinished` (101) just before it
is applied and the app restarts. `StartupAsync` returns false when the check or download
failed; start the app as installed either way.

The `Automation.Velopack.Wpf` types are only in the `-windows` builds of the package, so the
app must target `net10.0-windows` (or later) with `<UseWPF>true</UseWPF>`. Apps on plain
`net10.0` get everything else.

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

- .NET 10.0 or higher (`net10.0-windows` or higher for the WPF download window)
- Velopack NuGet package

## Project Structure

- **MeddlingIdiot.Velopack** - Main library project
- **Automation.Velopack.UnitTests** - xUnit test project

## License

[Specify your license here]
