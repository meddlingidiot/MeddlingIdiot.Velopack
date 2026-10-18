namespace Automation.Velopack.UnitTests;

public class VersionInformationTests
{
    [Test]
    public async Task FullVersion_ReturnsNonEmptyString()
    {
        // Act
        var fullVersion = VersionInformation.FullVersion;

        // Assert
        await Assert.That(fullVersion).IsNotNull();
        await Assert.That(fullVersion).IsNotEmpty();
    }

    [Test]
    public async Task Version_ReturnsVersionWithoutCommitHash()
    {
        // Act
        var version = VersionInformation.Version;

        // Assert
        await Assert.That(version).IsNotNull();
        await Assert.That(version).IsNotEmpty();
        await Assert.That(version).DoesNotContain("+");
    }

    [Test]
    public async Task Version_IsShorterThanOrEqualToFullVersion()
    {
        // Act
        var fullVersion = VersionInformation.FullVersion;
        var version = VersionInformation.Version;

        // Assert
        await Assert.That(version.Length <= fullVersion.Length).IsTrue();
    }

    [Test]
    public async Task FullVersion_ContainsVersion()
    {
        // Act
        var fullVersion = VersionInformation.FullVersion;
        var version = VersionInformation.Version;

        // Assert
        await Assert.That(fullVersion).StartsWith(version);
    }
}
