using Garethp.ModsOfMistriaGUI.Models;

namespace ModsOfMistriaGUITests;

public class SettingsStoreTest
{
    private string _temporaryDirectory = null!;
    private string _settingsPath = null!;

    [SetUp]
    public void SetUp()
    {
        _temporaryDirectory = Path.Combine(Path.GetTempPath(), $"momi-settings-{Guid.NewGuid():N}");
        _settingsPath = Path.Combine(_temporaryDirectory, "settings.json");
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_temporaryDirectory))
            Directory.Delete(_temporaryDirectory, true);
    }

    [Test]
    public void SavesAndLoadsSelectedPaths()
    {
        var settings = new Settings("C:/Games/Fields of Mistria", "C:/Users/test/mistria-mods");
        settings.ConfigLocation = "C:/Users/test/AppData/Local/FieldsOfMistria/beta";

        Assert.That(SettingsStore.TrySave(settings, _settingsPath), Is.True);

        var loaded = SettingsStore.Load(_settingsPath);
        Assert.That(loaded.MistriaLocation, Is.EqualTo(settings.MistriaLocation));
        Assert.That(loaded.ModsLocation, Is.EqualTo(settings.ModsLocation));
        Assert.That(loaded.ConfigLocation, Is.EqualTo(settings.ConfigLocation));
    }

    [Test]
    public void InvalidJsonFallsBackToEmptySettings()
    {
        Directory.CreateDirectory(_temporaryDirectory);
        File.WriteAllText(_settingsPath, "not json");

        var loaded = SettingsStore.Load(_settingsPath);

        Assert.That(loaded.MistriaLocation, Is.Empty);
        Assert.That(loaded.ModsLocation, Is.Empty);
        Assert.That(loaded.ConfigLocation, Is.Empty);
    }
}
