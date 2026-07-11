using Garethp.ModsOfMistriaInstallerLib;

namespace ModsOfMistriaInstallerLibTests;

[TestFixture]
[NonParallelizable]
public class ForkRuntimeOptionsTest
{
    private static readonly string[] Variables =
        ["MOMI_GAME_PATH", "MOMI_MODS_PATH", "MOMI_CONFIG_PATH"];

    private Dictionary<string, string?> _originalValues = null!;

    [SetUp]
    public void SetUp()
    {
        _originalValues = Variables.ToDictionary(
            variable => variable,
            Environment.GetEnvironmentVariable);

        foreach (var variable in Variables)
            Environment.SetEnvironmentVariable(variable, null);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var (variable, value) in _originalValues)
            Environment.SetEnvironmentVariable(variable, value);
    }

    [Test]
    public void ApplySetsAllThreeIsolationPaths()
    {
        ForkRuntimeOptions.Apply([
            "--game-dir", "game",
            "--mods-dir", "mods",
            "--config-dir", "config"
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(Environment.GetEnvironmentVariable("MOMI_GAME_PATH"), Is.EqualTo("game"));
            Assert.That(Environment.GetEnvironmentVariable("MOMI_MODS_PATH"), Is.EqualTo("mods"));
            Assert.That(Environment.GetEnvironmentVariable("MOMI_CONFIG_PATH"), Is.EqualTo("config"));
        });
    }

    [Test]
    public void ApplyRejectsPartialIsolationConfiguration()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            ForkRuntimeOptions.Apply(["--game-dir", "game"]));

        Assert.That(error!.Message, Does.Contain("all-or-none"));
    }

    [Test]
    public void ApplyRejectsMissingOptionValue()
    {
        Assert.Throws<ArgumentException>(() => ForkRuntimeOptions.Apply(["--game-dir"]));
    }
}
