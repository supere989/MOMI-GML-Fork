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
        settings.ModDiscoveryEnabled = true;
        settings.ModDiscoveryPromptShown = true;

        Assert.That(SettingsStore.TrySave(settings, _settingsPath), Is.True);

        var loaded = SettingsStore.Load(_settingsPath);
        Assert.That(loaded.MistriaLocation, Is.EqualTo(settings.MistriaLocation));
        Assert.That(loaded.ModsLocation, Is.EqualTo(settings.ModsLocation));
        Assert.That(loaded.ConfigLocation, Is.EqualTo(settings.ConfigLocation));
        Assert.That(loaded.ModDiscoveryEnabled, Is.True);
        Assert.That(loaded.ModDiscoveryPromptShown, Is.True);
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
        Assert.That(loaded.ModDiscoveryEnabled, Is.False);
        Assert.That(loaded.ModDiscoveryPromptShown, Is.False);
    }

    [Test]
    public void NewSettingsOfferDetectionWithoutEnablingIt()
    {
        var settings = new Settings();

        Assert.Multiple(() =>
        {
            Assert.That(settings.ModDiscoveryEnabled, Is.False);
            Assert.That(settings.ModDiscoveryPromptShown, Is.False);
            Assert.That(ModDiscoveryConsent.ShouldPrompt(settings), Is.True);
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public void RecordsDetectionConsentChoice(bool enabled)
    {
        var settings = new Settings();

        ModDiscoveryConsent.RecordChoice(settings, enabled);

        Assert.Multiple(() =>
        {
            Assert.That(settings.ModDiscoveryEnabled, Is.EqualTo(enabled));
            Assert.That(settings.ModDiscoveryPromptShown, Is.True);
            Assert.That(ModDiscoveryConsent.ShouldPrompt(settings), Is.False);
        });
    }
}
