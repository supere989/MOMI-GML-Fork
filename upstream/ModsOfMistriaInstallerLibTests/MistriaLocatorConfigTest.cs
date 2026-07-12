using Garethp.ModsOfMistriaInstallerLib;

namespace ModsOfMistriaInstallerLibTests;

[TestFixture]
public class MistriaLocatorConfigTest
{
    private string? _originalEnvironmentPath;
    private string? _originalGuiPath;
    private string _temporaryDirectory = null!;

    [SetUp]
    public void SetUp()
    {
        _originalEnvironmentPath = Environment.GetEnvironmentVariable("MOMI_CONFIG_PATH");
        _originalGuiPath = MistriaLocator.GameConfigLocationOverride;
        _temporaryDirectory = Path.Combine(Path.GetTempPath(), $"momi-config-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_temporaryDirectory);
        Environment.SetEnvironmentVariable("MOMI_CONFIG_PATH", null);
    }

    [TearDown]
    public void TearDown()
    {
        Environment.SetEnvironmentVariable("MOMI_CONFIG_PATH", _originalEnvironmentPath);
        MistriaLocator.GameConfigLocationOverride = _originalGuiPath;
        if (Directory.Exists(_temporaryDirectory))
            Directory.Delete(_temporaryDirectory, true);
    }

    [Test]
    public void UsesGuiSelectedGameConfigDirectory()
    {
        MistriaLocator.GameConfigLocationOverride = _temporaryDirectory;

        var locations = MistriaLocator.GetGameConfigDirectories().ToList();

        Assert.That(locations, Is.EqualTo(new[] { Path.GetFullPath(_temporaryDirectory) }));
    }
}
