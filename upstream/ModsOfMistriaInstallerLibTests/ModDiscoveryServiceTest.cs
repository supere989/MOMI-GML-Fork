using System.IO.Compression;
using System.Text;
using Garethp.ModsOfMistriaInstallerLib;

namespace ModsOfMistriaInstallerLibTests;

[TestFixture]
public class ModDiscoveryServiceTest
{
    private string _temporaryDirectory = null!;
    private string _downloadsDirectory = null!;
    private string _modsDirectory = null!;

    [SetUp]
    public void SetUp()
    {
        _temporaryDirectory = Path.Combine(Path.GetTempPath(), $"momi-discovery-{Guid.NewGuid():N}");
        _downloadsDirectory = Path.Combine(_temporaryDirectory, "downloads");
        _modsDirectory = Path.Combine(_temporaryDirectory, "mods");
        Directory.CreateDirectory(_downloadsDirectory);
        Directory.CreateDirectory(_modsDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_temporaryDirectory))
            Directory.Delete(_temporaryDirectory, true);
    }

    [Test]
    public void DiscoversValidPackagesAndIgnoresUnrelatedZips()
    {
        CreateModZip(Path.Combine(_downloadsDirectory, "Example.zip"), "Example Mod", "Test Author");
        CreateUnrelatedZip(Path.Combine(_downloadsDirectory, "Photos.zip"));

        var result = ModDiscoveryService.Discover([_downloadsDirectory], _modsDirectory);

        Assert.Multiple(() =>
        {
            Assert.That(result.Packages.Select(package => package.FileName), Is.EqualTo(new[] { "Example.zip" }));
            Assert.That(result.LocationsScanned, Is.EqualTo(1));
            Assert.That(result.ZipFilesInspected, Is.EqualTo(2));
        });
    }

    [Test]
    public void SearchesOneChildLevelButNotAnUnboundedDirectoryTree()
    {
        var child = Path.Combine(_downloadsDirectory, "Mod Downloads");
        var grandchild = Path.Combine(child, "Archive");
        Directory.CreateDirectory(grandchild);
        CreateModZip(Path.Combine(child, "Detected.zip"), "Detected Mod", "Test Author");
        CreateModZip(Path.Combine(grandchild, "TooDeep.zip"), "Deep Mod", "Test Author");

        var result = ModDiscoveryService.Discover([_downloadsDirectory], _modsDirectory);

        Assert.That(result.Packages.Select(package => package.FileName), Is.EqualTo(new[] { "Detected.zip" }));
    }

    [Test]
    public void ExcludesManagedModsAndDuplicateModIds()
    {
        CreateModZip(Path.Combine(_modsDirectory, "Installed.zip"), "Installed Mod", "Test Author");
        CreateModZip(Path.Combine(_downloadsDirectory, "Installed-copy.zip"), "Installed Mod", "Test Author");
        var oldCandidate = Path.Combine(_downloadsDirectory, "Candidate-old.zip");
        var newCandidate = Path.Combine(_downloadsDirectory, "Candidate-new.zip");
        CreateModZip(oldCandidate, "Candidate Mod", "Test Author");
        CreateModZip(newCandidate, "Candidate Mod", "Test Author");
        File.SetLastWriteTimeUtc(oldCandidate, DateTime.UtcNow.AddDays(-1));
        File.SetLastWriteTimeUtc(newCandidate, DateTime.UtcNow);

        var result = ModDiscoveryService.Discover(
            [_downloadsDirectory, _modsDirectory],
            _modsDirectory);

        Assert.Multiple(() =>
        {
            Assert.That(result.Packages, Has.Count.EqualTo(1));
            Assert.That(result.Packages[0].FileName, Is.EqualTo("Candidate-new.zip"));
            Assert.That(result.Packages[0].ModId, Is.EqualTo("test_author.candidate_mod"));
        });
    }

    private static void CreateModZip(string path, string name, string author)
    {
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
    }

    private static void CreateUnrelatedZip(string path)
    {
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        var entry = archive.CreateEntry("readme.txt");
        using var writer = new StreamWriter(entry.Open());
        writer.Write("not a mod");
    }
}
