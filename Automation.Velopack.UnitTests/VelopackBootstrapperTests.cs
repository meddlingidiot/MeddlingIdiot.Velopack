namespace Automation.Velopack.UnitTests;

// Every test swaps the static SettingsRoot/LogFolder and the VELOPACK_CHANNEL variable, so they
// cannot run alongside one another the way TUnit runs tests by default.
[NotInParallel]
public class VelopackBootstrapperTests : IDisposable
{
    private readonly string _globalChannelFile;
    private readonly string _globalFolder;
    private readonly string _appChannelFile;
    private readonly string _appFolder;
    private readonly string _globalPinFile;
    private readonly string _appPinFile;
    private readonly string? _originalEnvVar;
    private readonly string _originalSettingsRoot;
    private readonly string _originalLogFolder;
    private readonly string _sandbox;
    private const string TestAppName = "TestApp";

    public VelopackBootstrapperTests()
    {
        // Store original environment variable
        _originalEnvVar = Environment.GetEnvironmentVariable("VELOPACK_CHANNEL");

        // Every test gets its own empty folder in place of %LOCALAPPDATA% and C:\Temp, so the
        // real channel and pin files that installed apps read are never touched.
        _originalSettingsRoot = VelopackBootstrapper.SettingsRoot;
        _originalLogFolder = VelopackBootstrapper.LogFolder;
        _sandbox = Path.Combine(Path.GetTempPath(), "Automation.Velopack.UnitTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_sandbox);
        VelopackBootstrapper.SettingsRoot = _sandbox;
        VelopackBootstrapper.LogFolder = Path.Combine(_sandbox, "Logs");

        // Setup global channel file path
        _globalFolder = Path.Combine(_sandbox, VelopackBootstrapper.SharedDeptFolder);
        _globalChannelFile = Path.Combine(_globalFolder, ".channel");
        _globalPinFile = Path.Combine(_globalFolder, ".pinned");

        // Setup app-specific channel file path
        _appFolder = Path.Combine(_sandbox, TestAppName);
        _appChannelFile = Path.Combine(_appFolder, ".channel");
        _appPinFile = Path.Combine(_appFolder, ".pinned");

        // Clear environment variable for clean tests
        Environment.SetEnvironmentVariable("VELOPACK_CHANNEL", null);
    }

    public void Dispose()
    {
        // Restore original environment variable
        Environment.SetEnvironmentVariable("VELOPACK_CHANNEL", _originalEnvVar);

        VelopackBootstrapper.SettingsRoot = _originalSettingsRoot;
        VelopackBootstrapper.LogFolder = _originalLogFolder;

        if (Directory.Exists(_sandbox))
        {
            Directory.Delete(_sandbox, true);
        }
    }

    [Test]
    public async Task SettingsRoot_DefaultsToLocalApplicationData()
    {
        await Assert.That(_originalSettingsRoot).IsEqualTo(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
    }

    [Test]
    public async Task CreateChannelFile_CreatesGlobalFileWithDefaultChannel()
    {
        // Act
        var result = VelopackBootstrapper.CreateChannelFile(ChannelScope.Global, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(File.Exists(_globalChannelFile)).IsTrue();
        var content = File.ReadAllText(_globalChannelFile);
        await Assert.That(content).IsEqualTo("Prerelease");
    }

    [Test]
    public async Task CreateChannelFile_CreatesGlobalFileWithCustomChannel()
    {
        // Act
        var result = VelopackBootstrapper.CreateChannelFile(ChannelScope.Global, TestAppName, "Stable");

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(File.Exists(_globalChannelFile)).IsTrue();
        var content = File.ReadAllText(_globalChannelFile);
        await Assert.That(content).IsEqualTo("Stable");
    }

    [Test]
    public async Task CreateChannelFile_CreatesApplicationFileWithDefaultChannel()
    {
        // Act
        var result = VelopackBootstrapper.CreateChannelFile(ChannelScope.Application, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(File.Exists(_appChannelFile)).IsTrue();
        var content = File.ReadAllText(_appChannelFile);
        await Assert.That(content).IsEqualTo("Prerelease");
    }

    [Test]
    public async Task CreateChannelFile_CreatesApplicationFileWithCustomChannel()
    {
        // Act
        var result = VelopackBootstrapper.CreateChannelFile(ChannelScope.Application, TestAppName, "Stable");

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(File.Exists(_appChannelFile)).IsTrue();
        var content = File.ReadAllText(_appChannelFile);
        await Assert.That(content).IsEqualTo("Stable");
    }

    [Test]
    public async Task CreateChannelFile_OverwritesExistingGlobalFile()
    {
        // Arrange
        Directory.CreateDirectory(_globalFolder);
        File.WriteAllText(_globalChannelFile, "Stable");

        // Act
        var result = VelopackBootstrapper.CreateChannelFile(ChannelScope.Global, TestAppName, "Prerelease");

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(File.Exists(_globalChannelFile)).IsTrue();
        var content = File.ReadAllText(_globalChannelFile);
        await Assert.That(content).IsEqualTo("Prerelease");
    }

    [Test]
    public async Task CreateChannelFile_OverwritesExistingApplicationFile()
    {
        // Arrange
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appChannelFile, "Prerelease");

        // Act
        var result = VelopackBootstrapper.CreateChannelFile(ChannelScope.Application, TestAppName, "Stable");

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(File.Exists(_appChannelFile)).IsTrue();
        var content = File.ReadAllText(_appChannelFile);
        await Assert.That(content).IsEqualTo("Stable");
    }

    [Test]
    public async Task CreateChannelFile_CreatesGlobalDirectoryIfNotExists()
    {
        // Arrange
        if (Directory.Exists(_globalFolder))
        {
            Directory.Delete(_globalFolder, true);
        }

        // Act
        var result = VelopackBootstrapper.CreateChannelFile(ChannelScope.Global, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(Directory.Exists(_globalFolder)).IsTrue();
        await Assert.That(File.Exists(_globalChannelFile)).IsTrue();
    }

    [Test]
    public async Task CreateChannelFile_CreatesApplicationDirectoryIfNotExists()
    {
        // Arrange
        if (Directory.Exists(_appFolder))
        {
            Directory.Delete(_appFolder, true);
        }

        // Act
        var result = VelopackBootstrapper.CreateChannelFile(ChannelScope.Application, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(Directory.Exists(_appFolder)).IsTrue();
        await Assert.That(File.Exists(_appChannelFile)).IsTrue();
    }

    [Test]
    public async Task ResolveChannel_ReturnsStable_WhenNoOverridesExist()
    {
        // Act
        var channel = VelopackBootstrapper.ResolveChannel(TestAppName);

        // Assert
        await Assert.That(channel).IsEqualTo("Stable");
    }

    [Test]
    public async Task ResolveChannel_ReturnsEnvironmentVariable_WhenSet()
    {
        // Arrange
        Environment.SetEnvironmentVariable("VELOPACK_CHANNEL", "Development");

        // Act
        var channel = VelopackBootstrapper.ResolveChannel(TestAppName);

        // Assert
        await Assert.That(channel).IsEqualTo("Development");
    }

    [Test]
    public async Task ResolveChannel_ReturnsChannelFromGlobalFile_WhenFileExists()
    {
        // Arrange
        Directory.CreateDirectory(_globalFolder);
        File.WriteAllText(_globalChannelFile, "Beta");

        // Act
        var channel = VelopackBootstrapper.ResolveChannel(TestAppName);

        // Assert
        await Assert.That(channel).IsEqualTo("Beta");
    }

    [Test]
    public async Task ResolveChannel_ReturnsChannelFromAppFile_WhenFileExists()
    {
        // Arrange
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appChannelFile, "Alpha");

        // Act
        var channel = VelopackBootstrapper.ResolveChannel(TestAppName);

        // Assert
        await Assert.That(channel).IsEqualTo("Alpha");
    }

    [Test]
    public async Task ResolveChannel_PrioritizesGlobalFileOverAppFile()
    {
        // Arrange
        Directory.CreateDirectory(_globalFolder);
        File.WriteAllText(_globalChannelFile, "GlobalChannel");
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appChannelFile, "AppChannel");

        // Act
        var channel = VelopackBootstrapper.ResolveChannel(TestAppName);

        // Assert
        await Assert.That(channel).IsEqualTo("GlobalChannel");
    }

    [Test]
    public async Task ResolveChannel_TrimsWhitespaceFromGlobalFile()
    {
        // Arrange
        Directory.CreateDirectory(_globalFolder);
        File.WriteAllText(_globalChannelFile, "  Beta  \n");

        // Act
        var channel = VelopackBootstrapper.ResolveChannel(TestAppName);

        // Assert
        await Assert.That(channel).IsEqualTo("Beta");
    }

    [Test]
    public async Task ResolveChannel_TrimsWhitespaceFromAppFile()
    {
        // Arrange
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appChannelFile, "  Gamma  \r\n");

        // Act
        var channel = VelopackBootstrapper.ResolveChannel(TestAppName);

        // Assert
        await Assert.That(channel).IsEqualTo("Gamma");
    }

    [Test]
    public async Task ResolveChannel_ReturnsStable_WhenGlobalFileExistsButIsEmpty()
    {
        // Arrange
        Directory.CreateDirectory(_globalFolder);
        File.WriteAllText(_globalChannelFile, "   ");

        // Act
        var channel = VelopackBootstrapper.ResolveChannel(TestAppName);

        // Assert
        await Assert.That(channel).IsEqualTo("Stable");
    }

    [Test]
    public async Task ResolveChannel_FallsBackToAppFile_WhenGlobalFileIsEmpty()
    {
        // Arrange
        Directory.CreateDirectory(_globalFolder);
        File.WriteAllText(_globalChannelFile, "   ");
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appChannelFile, "AppFallback");

        // Act
        var channel = VelopackBootstrapper.ResolveChannel(TestAppName);

        // Assert
        await Assert.That(channel).IsEqualTo("AppFallback");
    }

    [Test]
    public async Task ResolveChannel_PrioritizesEnvironmentVariableOverAllFiles()
    {
        // Arrange
        Environment.SetEnvironmentVariable("VELOPACK_CHANNEL", "EnvChannel");
        Directory.CreateDirectory(_globalFolder);
        File.WriteAllText(_globalChannelFile, "GlobalChannel");
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appChannelFile, "AppChannel");

        // Act
        var channel = VelopackBootstrapper.ResolveChannel(TestAppName);

        // Assert
        await Assert.That(channel).IsEqualTo("EnvChannel");
    }

    [Test]
    public async Task CreateChannelFile_ThrowsIfInvalidChannel()
    {
        // Act & Assert
        await Assert.That(() =>
            VelopackBootstrapper.CreateChannelFile(ChannelScope.Global, TestAppName, "Invalid")).Throws<ArgumentException>();
    }

    [Test]
    public async Task ReadChannelFile_ReturnsNullIfFileDoesNotExist()
    {
        // Act
        var result = VelopackBootstrapper.ReadChannelFile(ChannelScope.Global, TestAppName);

        // Assert
        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task ReadChannelFile_ReturnsValueFromGlobalFile()
    {
        // Arrange
        VelopackBootstrapper.CreateChannelFile(ChannelScope.Global, TestAppName, "Stable");

        // Act
        var result = VelopackBootstrapper.ReadChannelFile(ChannelScope.Global, TestAppName);

        // Assert
        await Assert.That(result).IsEqualTo("Stable");
    }

    [Test]
    public async Task ReadChannelFile_ReturnsValueFromApplicationFile()
    {
        // Arrange
        VelopackBootstrapper.CreateChannelFile(ChannelScope.Application, TestAppName, "Prerelease");

        // Act
        var result = VelopackBootstrapper.ReadChannelFile(ChannelScope.Application, TestAppName);

        // Assert
        await Assert.That(result).IsEqualTo("Prerelease");
    }

    [Test]
    public async Task ReadChannelFile_TrimsWhitespace()
    {
        // Arrange
        Directory.CreateDirectory(_globalFolder);
        File.WriteAllText(_globalChannelFile, "  Prerelease  \n");

        // Act
        var result = VelopackBootstrapper.ReadChannelFile(ChannelScope.Global, TestAppName);

        // Assert
        await Assert.That(result).IsEqualTo("Prerelease");
    }

    [Test]
    public async Task Resolve_HandlesNonExistentFiles()
    {
        // Arrange - ensure files don't exist
        if (File.Exists(_globalChannelFile))
        {
            File.Delete(_globalChannelFile);
        }
        if (File.Exists(_appChannelFile))
        {
            File.Delete(_appChannelFile);
        }

        // Act
        var channel = VelopackBootstrapper.ResolveChannel(TestAppName);

        // Assert
        await Assert.That(channel).IsEqualTo("Stable");
    }

    [Test]
    public void Startup_SkipsUpdateCheck_WhenSkipUpdateFlagProvided()
    {
        // Arrange
        var args = new[] { "--skip-update" };

        // Act - should return immediately without throwing
        VelopackBootstrapper.Startup(TestAppName, args);

        // Assert - if we get here without exception, the test passed
    }

    [Test]
    public void Startup_SkipsUpdateCheck_WhenSkipUpdateFlagProvidedWithOtherArgs()
    {
        // Arrange
        var args = new[] { "--some-arg", "--skip-update", "--another-arg" };

        // Act - should return immediately without throwing
        VelopackBootstrapper.Startup(TestAppName, args);

        // Assert - if we get here without exception, the test passed
    }

    [Test]
    public void Startup_SkipsUpdateCheck_CaseInsensitive()
    {
        // Arrange
        var args = new[] { "--SKIP-UPDATE" };

        // Act - should return immediately without throwing
        VelopackBootstrapper.Startup(TestAppName, args);

        // Assert - if we get here without exception, the test passed
    }

    [Test]
    public void Startup_SkipsUpdateCheck_MixedCase()
    {
        // Arrange
        var args = new[] { "--Skip-Update" };

        // Act - should return immediately without throwing
        VelopackBootstrapper.Startup(TestAppName, args);

        // Assert - if we get here without exception, the test passed
    }

    #region StartupAsync and Progress Tests

    [Test]
    public async Task StartupAsync_ReturnsTrueWithoutProgress_WhenSkipUpdateFlagProvided()
    {
        // Arrange
        var reported = new List<int>();

        // Act
        var result = await VelopackBootstrapper.StartupAsync(TestAppName, ["--skip-update"], reported.Add);

        // Assert - a skipped check never opens a download window
        await Assert.That(result).IsTrue();
        await Assert.That(reported).IsEmpty();
    }

    [Test]
    public async Task StartupAsync_ReturnsTrueWithoutProgress_WhenVersionIsPinned()
    {
        // Arrange
        VelopackBootstrapper.CreatePinFile(ChannelScope.Application, TestAppName, true);
        var reported = new List<int>();

        // Act
        var result = await VelopackBootstrapper.StartupAsync(TestAppName, [], reported.Add);

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(reported).IsEmpty();
    }

    [Test]
    public async Task StartupAsync_ReturnsFalse_WhenTheUpdateCheckFails()
    {
        // Arrange - the test host is not a Velopack install, so the check throws. The feed is
        // pointed at a closed local port so nothing here can reach a real container.
        var originalSource = Environment.GetEnvironmentVariable("VELOPACK_SOURCE_URL");
        Environment.SetEnvironmentVariable("VELOPACK_SOURCE_URL", "http://127.0.0.1:9/");
        var reported = new List<int>();

        try
        {
            // Act
            var result = await VelopackBootstrapper.StartupAsync(TestAppName, [], reported.Add);

            // Assert - the failure is reported, not thrown, and no window was asked for
            await Assert.That(result).IsFalse();
            await Assert.That(reported).IsEmpty();
        }
        finally
        {
            Environment.SetEnvironmentVariable("VELOPACK_SOURCE_URL", originalSource);
        }
    }

    [Test]
    public async Task Report_PassesValueToCallback()
    {
        // Arrange
        var reported = new List<int>();

        // Act
        VelopackBootstrapper.Report(TestAppName, reported.Add, VelopackBootstrapper.DownloadStarting);
        VelopackBootstrapper.Report(TestAppName, reported.Add, 42);
        VelopackBootstrapper.Report(TestAppName, reported.Add, VelopackBootstrapper.DownloadFinished);

        // Assert
        await Assert.That(reported).IsEquivalentTo(new[] { -1, 42, 101 });
    }

    [Test]
    public void Report_DoesNothing_WhenCallbackIsNull()
    {
        // Act & Assert - should not throw
        VelopackBootstrapper.Report(TestAppName, null, 42);
    }

    [Test]
    public async Task Report_LogsAndSwallowsCallbackException()
    {
        // Arrange - a callback that throws, as one writing to a closed window might
        Action<int> throwing = _ => throw new InvalidOperationException("window closed");

        // Act - must not throw, or the update would stop half way
        VelopackBootstrapper.Report(TestAppName, throwing, 42);

        // Assert
        var log = File.ReadAllText(Path.Combine(VelopackBootstrapper.LogFolder, $"{TestAppName}-Log.txt"));
        await Assert.That(log).Contains("Progress callback threw at 42: window closed");
    }

    #endregion

    #region Pin File Tests

    [Test]
    public async Task CreatePinFile_CreatesGlobalPinFile()
    {
        // Act
        var result = VelopackBootstrapper.CreatePinFile(ChannelScope.Global, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(File.Exists(_globalPinFile)).IsTrue();
        var content = File.ReadAllText(_globalPinFile);
        await Assert.That(content).IsEqualTo("true");
    }

    [Test]
    public async Task CreatePinFile_CreatesApplicationPinFile()
    {
        // Act
        var result = VelopackBootstrapper.CreatePinFile(ChannelScope.Application, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(File.Exists(_appPinFile)).IsTrue();
        var content = File.ReadAllText(_appPinFile);
        await Assert.That(content).IsEqualTo("true");
    }

    [Test]
    public async Task CreatePinFile_DeletesFileWhenPinnedIsFalse()
    {
        // Arrange
        VelopackBootstrapper.CreatePinFile(ChannelScope.Application, TestAppName, true);
        await Assert.That(File.Exists(_appPinFile)).IsTrue();

        // Act
        var result = VelopackBootstrapper.CreatePinFile(ChannelScope.Application, TestAppName, false);

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(File.Exists(_appPinFile)).IsFalse();
    }

    [Test]
    public async Task CreatePinFile_CreatesDirectoryIfNotExists()
    {
        // Arrange
        if (Directory.Exists(_appFolder))
        {
            Directory.Delete(_appFolder, true);
        }

        // Act
        var result = VelopackBootstrapper.CreatePinFile(ChannelScope.Application, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(Directory.Exists(_appFolder)).IsTrue();
        await Assert.That(File.Exists(_appPinFile)).IsTrue();
    }

    [Test]
    public async Task ReadPinFile_ReturnsNullWhenFileDoesNotExist()
    {
        // Act
        var result = VelopackBootstrapper.ReadPinFile(ChannelScope.Application, TestAppName);

        // Assert
        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task ReadPinFile_ReturnsTrueWhenFileContainsTrue()
    {
        // Arrange
        VelopackBootstrapper.CreatePinFile(ChannelScope.Application, TestAppName, true);

        // Act
        var result = VelopackBootstrapper.ReadPinFile(ChannelScope.Application, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task ReadPinFile_ReturnsTrueWhenFileContains1()
    {
        // Arrange
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appPinFile, "1");

        // Act
        var result = VelopackBootstrapper.ReadPinFile(ChannelScope.Application, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task ReadPinFile_IsCaseInsensitive()
    {
        // Arrange
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appPinFile, "TRUE");

        // Act
        var result = VelopackBootstrapper.ReadPinFile(ChannelScope.Application, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task ReadPinFile_TrimsWhitespace()
    {
        // Arrange
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appPinFile, "  true  \n");

        // Act
        var result = VelopackBootstrapper.ReadPinFile(ChannelScope.Application, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task ReadPinFile_ReadsFromGlobalScope()
    {
        // Arrange
        VelopackBootstrapper.CreatePinFile(ChannelScope.Global, TestAppName, true);

        // Act
        var result = VelopackBootstrapper.ReadPinFile(ChannelScope.Global, TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task IsVersionPinned_ReturnsFalseWhenNoPinFilesExist()
    {
        // Act
        var result = VelopackBootstrapper.IsVersionPinned(TestAppName);

        // Assert
        await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task IsVersionPinned_ReturnsTrueWhenApplicationPinFileExists()
    {
        // Arrange
        VelopackBootstrapper.CreatePinFile(ChannelScope.Application, TestAppName, true);

        // Act
        var result = VelopackBootstrapper.IsVersionPinned(TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task IsVersionPinned_ReturnsTrueWhenGlobalPinFileExists()
    {
        // Arrange
        VelopackBootstrapper.CreatePinFile(ChannelScope.Global, TestAppName, true);

        // Act
        var result = VelopackBootstrapper.IsVersionPinned(TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task IsVersionPinned_PrioritizesApplicationPinFileOverGlobal()
    {
        // Arrange
        Directory.CreateDirectory(_globalFolder);
        File.WriteAllText(_globalPinFile, "false");
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appPinFile, "true");

        // Act
        var result = VelopackBootstrapper.IsVersionPinned(TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task IsVersionPinned_AcceptsNumericOne()
    {
        // Arrange
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appPinFile, "1");

        // Act
        var result = VelopackBootstrapper.IsVersionPinned(TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task IsVersionPinned_IsCaseInsensitive()
    {
        // Arrange
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appPinFile, "True");

        // Act
        var result = VelopackBootstrapper.IsVersionPinned(TestAppName);

        // Assert
        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task IsVersionPinned_ReturnsFalseForInvalidContent()
    {
        // Arrange
        Directory.CreateDirectory(_appFolder);
        File.WriteAllText(_appPinFile, "not-a-boolean");

        // Act
        var result = VelopackBootstrapper.IsVersionPinned(TestAppName);

        // Assert
        await Assert.That(result).IsFalse();
    }

    [Test]
    public void Startup_SkipsUpdateCheck_WhenVersionIsPinned()
    {
        // Arrange
        VelopackBootstrapper.CreatePinFile(ChannelScope.Application, TestAppName, true);

        // Act - should return immediately without throwing
        VelopackBootstrapper.Startup(TestAppName);

        // Assert - if we get here without exception, the test passed
    }

    [Test]
    public void Startup_SkipsUpdateCheck_WhenGlobalVersionIsPinned()
    {
        // Arrange
        VelopackBootstrapper.CreatePinFile(ChannelScope.Global, TestAppName, true);

        // Act - should return immediately without throwing
        VelopackBootstrapper.Startup(TestAppName);

        // Assert - if we get here without exception, the test passed
    }

    #endregion

    #region DeleteChannelFile Tests

    [Test]
    public async Task DeleteChannelFile_DeletesGlobalChannelFile_WithoutAppName()
    {
        // Arrange
        VelopackBootstrapper.CreateChannelFile(ChannelScope.Global, TestAppName, "Prerelease");
        await Assert.That(File.Exists(_globalChannelFile)).IsTrue();

        // Act
        VelopackBootstrapper.DeleteChannelFile(ChannelScope.Global);

        // Assert
        await Assert.That(File.Exists(_globalChannelFile)).IsFalse();
    }

    [Test]
    public async Task DeleteChannelFile_DeletesGlobalChannelFile_WithNullAppName()
    {
        // Arrange
        VelopackBootstrapper.CreateChannelFile(ChannelScope.Global, TestAppName, "Prerelease");
        await Assert.That(File.Exists(_globalChannelFile)).IsTrue();

        // Act
        VelopackBootstrapper.DeleteChannelFile(ChannelScope.Global, null);

        // Assert
        await Assert.That(File.Exists(_globalChannelFile)).IsFalse();
    }

    [Test]
    public async Task DeleteChannelFile_DeletesApplicationChannelFile_WithAppName()
    {
        // Arrange
        VelopackBootstrapper.CreateChannelFile(ChannelScope.Application, TestAppName, "Stable");
        await Assert.That(File.Exists(_appChannelFile)).IsTrue();

        // Act
        VelopackBootstrapper.DeleteChannelFile(ChannelScope.Application, TestAppName);

        // Assert
        await Assert.That(File.Exists(_appChannelFile)).IsFalse();
    }

    [Test]
    public async Task DeleteChannelFile_DoesNotThrow_WhenFileDoesNotExist()
    {
        // Arrange - ensure file doesn't exist
        if (File.Exists(_globalChannelFile))
        {
            File.Delete(_globalChannelFile);
        }

        // Act & Assert - should not throw
        VelopackBootstrapper.DeleteChannelFile(ChannelScope.Global);
        await Assert.That(File.Exists(_globalChannelFile)).IsFalse();
    }

    [Test]
    public async Task DeleteChannelFile_OnlyDeletesTargetedScope()
    {
        // Arrange
        VelopackBootstrapper.CreateChannelFile(ChannelScope.Global, TestAppName, "Prerelease");
        VelopackBootstrapper.CreateChannelFile(ChannelScope.Application, TestAppName, "Stable");
        await Assert.That(File.Exists(_globalChannelFile)).IsTrue();
        await Assert.That(File.Exists(_appChannelFile)).IsTrue();

        // Act - delete only global
        VelopackBootstrapper.DeleteChannelFile(ChannelScope.Global);

        // Assert
        await Assert.That(File.Exists(_globalChannelFile)).IsFalse();
        await Assert.That(File.Exists(_appChannelFile)).IsTrue();
    }

    #endregion
}
