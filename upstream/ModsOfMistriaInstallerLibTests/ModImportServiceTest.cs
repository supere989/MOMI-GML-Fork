using System.IO.Compression;
using System.Text;
using Garethp.ModsOfMistriaInstallerLib;

namespace ModsOfMistriaInstallerLibTests;

[TestFixture]
public class ModImportServiceTest
{
    private string _temporaryDirectory = null!;
    private string _sourceDirectory = null!;
    private string _modsDirectory = null!;

    [SetUp]
    public void SetUp()
    {
        _temporaryDirectory = Path.Combine(Path.GetTempPath(), $"momi-import-{Guid.NewGuid():N}");
        _sourceDirectory = Path.Combine(_temporaryDirectory, "downloads");
        _modsDirectory = Path.Combine(_temporaryDirectory, "mods");
        Directory.CreateDirectory(_sourceDirectory);
        Directory.CreateDirectory(_modsDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_temporaryDirectory))
            Directory.Delete(_temporaryDirectory, true);
    }

    [Test]
    public void ImportsValidatedZipIntoModsFolder()
    {
        var source = CreateModZip("Example.zip", "Example Mod", "Test Author");

        var imported = ModImportService.ImportZipFiles([source], _modsDirectory);

        Assert.Multiple(() =>
        {
            Assert.That(imported, Has.Count.EqualTo(1));
            Assert.That(imported[0].ModId, Is.EqualTo("test_author.example_mod"));
            Assert.That(File.Exists(Path.Combine(_modsDirectory, "Example.zip")), Is.True);
        });
    }

    [Test]
    public void RejectsPackageWithoutManifest()
    {
        var source = Path.Combine(_sourceDirectory, "Invalid.zip");
        using (var archive = ZipFile.Open(source, ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry("readme.txt");
            using var writer = new StreamWriter(entry.Open());
            writer.Write("not a mod");
        }

        Assert.Throws<InvalidDataException>(() => ModImportService.InspectZip(source));
    }

    [Test]
    public void RejectsExistingPackageWithSameModId()
    {
        CreateModZip(Path.Combine(_modsDirectory, "Installed.zip"), "Example Mod", "Test Author");
        var replacement = CreateModZip("Replacement.zip", "Example Mod", "Test Author");

        var exception = Assert.Throws<InvalidDataException>(() =>
            ModImportService.ImportZipFiles([replacement], _modsDirectory));

        Assert.That(exception!.Message, Does.Contain("already managed"));
        Assert.That(File.Exists(Path.Combine(_modsDirectory, "Replacement.zip")), Is.False);
    }

    [Test]
    public void TreatsPackageAlreadyInModsFolderAsImported()
    {
        var source = CreateModZip(
            Path.Combine(_modsDirectory, "AlreadyThere.zip"),
            "Already There",
            "Test Author");

        var imported = ModImportService.ImportZipFiles([source], _modsDirectory);

        Assert.That(imported.Single().ModId, Is.EqualTo("test_author.already_there"));
    }

    private string CreateModZip(string fileName, string name, string author)
    {
        var path = Path.IsPathRooted(fileName) ? fileName : Path.Combine(_sourceDirectory, fileName);
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        var entry = archive.CreateEntry("Example/manifest.json");
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write("""
            {
              "name": "NAME",
              "author": "AUTHOR",
              "version": "1.0.0",
              "minInstallerVersion": "0.12.0",
              "manifestVersion": 1
            }
            """.Replace("NAME", name).Replace("AUTHOR", author));
        return path;
    }
}
