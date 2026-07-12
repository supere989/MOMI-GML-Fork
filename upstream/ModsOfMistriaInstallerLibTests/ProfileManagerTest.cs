using Garethp.ModsOfMistriaInstallerLib;

namespace ModsOfMistriaInstallerLibTests;

[TestFixture]
public class ProfileManagerTest
{
    private string _temporaryDirectory = null!;

    [SetUp]
    public void SetUp()
    {
        _temporaryDirectory = Path.Combine(Path.GetTempPath(), $"momi-profile-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_temporaryDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_temporaryDirectory))
            Directory.Delete(_temporaryDirectory, true);
    }

    [Test]
    public void EnablesImportedModsWithoutDuplicatingProfileEntries()
    {
        var manager = new ProfileManager(_temporaryDirectory);
        manager.SaveCurrentProfile(["existing.mod"], ["existing.mod"]);

        manager.EnableModsInCurrentProfile(["new.mod", "NEW.MOD"]);

        var (enabled, loadOrder) = manager.GetCurrentProfile();
        Assert.Multiple(() =>
        {
            Assert.That(enabled, Is.EqualTo(new[] { "existing.mod", "new.mod" }));
            Assert.That(loadOrder, Is.EqualTo(new[] { "existing.mod", "new.mod" }));
        });
    }
}
