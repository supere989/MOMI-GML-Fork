using Garethp.ModsOfMistriaInstallerLib.ModTypes;
using Newtonsoft.Json.Linq;
using System.IO.Compression;

namespace ModsOfMistriaInstallerLibTests.ModTypes;

public class ModDeploymentSchemaTest
{
    private string _temporaryDirectory = null!;

    [SetUp]
    public void SetUp() =>
        _temporaryDirectory = Path.Combine(Path.GetTempPath(), $"momi-migration-{Guid.NewGuid():N}");

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_temporaryDirectory)) Directory.Delete(_temporaryDirectory, true);
    }

    [Test]
    public void LegacySchemaKeepsEveryDeploymentMechanismAvailable()
    {
        var mod = CreateMod(1, "0.12.0");

        Assert.That(ModDeploymentSchema.IsLegacy(mod), Is.True);
        Assert.That(ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Json), Is.True);
        Assert.That(ModDeploymentSchema.Uses(mod, ModDeploymentSchema.GmlPatches), Is.True);
    }

    [Test]
    public void CurrentSchemaRunsOnlyDeclaredDeploymentMechanisms()
    {
        var mod = CreateMod(2, "0.90.0", [ModDeploymentSchema.Json]);

        Assert.That(ModDeploymentSchema.IsLegacy(mod), Is.False);
        Assert.That(ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Json), Is.True);
        Assert.That(ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Mist), Is.False);
    }

    [Test]
    public void MigrationBacksUpManifestAndDeclaresDetectedMechanisms()
    {
        var mod = CreateMod(1, "0.12.0");
        File.WriteAllText(Path.Combine(_temporaryDirectory, "content.json"), "{}");
        File.WriteAllText(Path.Combine(_temporaryDirectory, "script.mist"), "test");

        var result = ModMigrationService.MigrateToCurrentSchema(mod);

        Assert.That(result.Succeeded, Is.True);
        Assert.That(File.Exists(Path.Combine(_temporaryDirectory, "manifest.json.momi-v1.bak")), Is.True);
        var migrated = JObject.Parse(File.ReadAllText(Path.Combine(_temporaryDirectory, "manifest.json")));
        Assert.That(migrated["manifestVersion"]!.Value<int>(), Is.EqualTo(2));
        Assert.That(migrated["deployments"]!.Values<string>(),
            Is.EquivalentTo(new[] { ModDeploymentSchema.Json, ModDeploymentSchema.Mist }));
    }

    [Test]
    public void MigrationRefusesPreEngineModWithoutWritingFiles()
    {
        var mod = CreateMod(1, "0.1.3");

        var result = ModMigrationService.MigrateToCurrentSchema(mod);

        Assert.That(result.Succeeded, Is.False);
        Assert.That(File.Exists(Path.Combine(_temporaryDirectory, "manifest.json.momi-v1.bak")), Is.False);
        var manifest = JObject.Parse(File.ReadAllText(Path.Combine(_temporaryDirectory, "manifest.json")));
        Assert.That(manifest["manifestVersion"]!.Value<int>(), Is.EqualTo(1));
    }

    [Test]
    public void MigrationRefusesToGuessRawGmlPatchSemantics()
    {
        var mod = CreateMod(1, "0.12.0");
        File.WriteAllText(Path.Combine(_temporaryDirectory, "unmapped.gml"), "show_debug_message(\"test\");");

        var result = ModMigrationService.MigrateToCurrentSchema(mod);

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Message, Does.Contain("Raw GML"));
    }

    [Test]
    public void ArchiveMigrationCreatesReviewCopyWithoutChangingSource()
    {
        Directory.CreateDirectory(_temporaryDirectory);
        var archivePath = Path.Combine(_temporaryDirectory, "fixture.zip");
        using (var archive = ZipFile.Open(archivePath, ZipArchiveMode.Create))
        {
            WriteEntry(archive, "Fixture/manifest.json", """
                {
                  "name": "Fixture",
                  "author": "Tests",
                  "version": "1.0.0",
                  "minInstallerVersion": "0.12.0",
                  "manifestVersion": 1
                }
                """);
            WriteEntry(archive, "Fixture/content.json", "{}");
        }

        using var mod = ZipMod.FromZipFile(archivePath)!;
        var result = ModMigrationService.MigrateToCurrentSchema(mod);

        Assert.That(result.Succeeded, Is.True);
        using var source = ZipFile.OpenRead(archivePath);
        Assert.That(ReadEntry(source, "Fixture/manifest.json"), Does.Contain("\"manifestVersion\": 1"));
        var migratedPath = Path.Combine(_temporaryDirectory, ".momi-migrations", "fixture-schema2.zip");
        using var migrated = ZipFile.OpenRead(migratedPath);
        var migratedManifest = JObject.Parse(ReadEntry(migrated, "Fixture/manifest.json"));
        Assert.That(migratedManifest["manifestVersion"]!.Value<int>(), Is.EqualTo(2));
        Assert.That(migratedManifest["deployments"]!.Values<string>(),
            Is.EquivalentTo(new[] { ModDeploymentSchema.Json }));
    }

    private FolderMod CreateMod(int manifestVersion, string minimumVersion, string[]? deployments = null)
    {
        Directory.CreateDirectory(_temporaryDirectory);
        var manifest = new JObject
        {
            ["name"] = "Fixture",
            ["author"] = "Tests",
            ["version"] = "1.0.0",
            ["minInstallerVersion"] = minimumVersion,
            ["manifestVersion"] = manifestVersion
        };
        if (deployments is not null) manifest["deployments"] = new JArray(deployments);
        File.WriteAllText(Path.Combine(_temporaryDirectory, "manifest.json"), manifest.ToString());
        return FolderMod.FromManifest(_temporaryDirectory);
    }

    private static void WriteEntry(ZipArchive archive, string path, string content)
    {
        using var writer = new StreamWriter(archive.CreateEntry(path).Open());
        writer.Write(content);
    }

    private static string ReadEntry(ZipArchive archive, string path)
    {
        using var reader = new StreamReader(archive.GetEntry(path)!.Open());
        return reader.ReadToEnd();
    }
}
