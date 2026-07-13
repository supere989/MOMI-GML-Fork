using Garethp.ModsOfMistriaGUI.Models;
using Garethp.ModsOfMistriaInstallerLib.ModTypes;

namespace ModsOfMistriaGUITests;

public class ModModelMigrationTest
{
    private string _temporaryDirectory = null!;

    [SetUp]
    public void SetUp()
    {
        _temporaryDirectory = Path.Combine(Path.GetTempPath(), $"momi-gui-schema-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_temporaryDirectory);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_temporaryDirectory, true);

    [TestCase(1, true)]
    [TestCase(2, false)]
    public void ReportsWhetherMigrationActionIsNeeded(int schemaVersion, bool expected)
    {
        File.WriteAllText(Path.Combine(_temporaryDirectory, "manifest.json"), $$"""
            {
              "name": "Fixture",
              "author": "Tests",
              "version": "1.0.0",
              "minInstallerVersion": "0.90.0",
              "manifestVersion": {{schemaVersion}},
              "deployments": ["json"]
            }
            """);

        var model = new ModModel(FolderMod.FromManifest(_temporaryDirectory));

        Assert.That(model.IsLegacySchema, Is.EqualTo(expected));
    }

    [Test]
    public void SelectionDoesNotChangeEnabledState()
    {
        File.WriteAllText(Path.Combine(_temporaryDirectory, "manifest.json"), """
            {
              "name": "Fixture",
              "author": "Tests",
              "version": "1.0.0",
              "minInstallerVersion": "0.90.0",
              "manifestVersion": 2,
              "deployments": ["json"]
            }
            """);
        var model = new ModModel(FolderMod.FromManifest(_temporaryDirectory));
        var enabledBeforeSelection = model.Enabled;

        model.IsSelected = true;

        Assert.Multiple(() =>
        {
            Assert.That(model.IsSelected, Is.True);
            Assert.That(model.Enabled, Is.EqualTo(enabledBeforeSelection));
        });
    }
}
