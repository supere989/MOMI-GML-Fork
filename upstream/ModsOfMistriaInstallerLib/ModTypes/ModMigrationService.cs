using Newtonsoft.Json.Linq;
using System.IO.Compression;
using Tomlyn;
using Tomlyn.Model;

namespace Garethp.ModsOfMistriaInstallerLib.ModTypes;

public sealed record ModMigrationResult(bool Succeeded, string Message, string? BackupPath = null);

public static class ModMigrationService
{
    private static readonly Version NewEngineMinimum = new(0, 12);

    public static ModMigrationResult MigrateToCurrentSchema(IMod mod)
    {
        if (!ModDeploymentSchema.IsLegacy(mod))
            return new ModMigrationResult(false, "This mod already uses the current deployment schema.");

        if (!Version.TryParse(mod.GetMinimumInstallerVersion(), out var minimumVersion) ||
            minimumVersion < NewEngineMinimum)
        {
            return new ModMigrationResult(false,
                "This mod targets the pre-0.12 game engine and requires a manual content conversion.");
        }

        var unreferencedGml = ModDeploymentSchema.FindUnreferencedGmlFiles(mod);
        if (unreferencedGml.Count > 0)
        {
            return new ModMigrationResult(false,
                "Raw GML cannot be migrated automatically. Declare anchors and operations for: " +
                string.Join(", ", unreferencedGml));
        }

        var deployments = ModDeploymentSchema.Detect(mod);
        if (deployments.Count == 0)
            return new ModMigrationResult(false, "No supported deployment mechanisms were detected.");

        if (mod is ZipMod or RarMod)
            return MigrateArchive(mod, deployments);
        if (mod is not FolderMod)
            return new ModMigrationResult(false, "This package type cannot be migrated automatically.");

        var root = mod.GetLocation();
        var jsonPath = Path.Combine(root, "manifest.json");
        var tomlPath = Path.Combine(root, "manifest.toml");
        var manifestPath = File.Exists(jsonPath) ? jsonPath : tomlPath;
        if (!File.Exists(manifestPath))
            return new ModMigrationResult(false, "The mod manifest could not be found.");

        var backupPath = manifestPath + ".momi-v1.bak";
        if (File.Exists(backupPath))
            return new ModMigrationResult(false, $"Migration backup already exists: {backupPath}");

        var temporaryPath = manifestPath + $".{Guid.NewGuid():N}.tmp";
        try
        {
            var migrated = manifestPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? MigrateJson(File.ReadAllText(manifestPath), deployments)
                : MigrateToml(File.ReadAllText(manifestPath), deployments);

            File.WriteAllText(temporaryPath, migrated);
            File.Copy(manifestPath, backupPath, false);
            File.Move(temporaryPath, manifestPath, true);
            return new ModMigrationResult(true,
                $"Migrated to manifest schema {ModDeploymentSchema.CurrentManifestVersion}. " +
                $"Detected deployments: {string.Join(", ", deployments)}.", backupPath);
        }
        catch (Exception exception)
        {
            return new ModMigrationResult(false, $"Migration failed: {exception.Message}");
        }
        finally
        {
            try { File.Delete(temporaryPath); }
            catch { /* Best-effort cleanup only. */ }
        }
    }

    private static ModMigrationResult MigrateArchive(IMod mod, IReadOnlyCollection<string> deployments)
    {
        var sourcePath = mod.GetLocation();
        if (!File.Exists(sourcePath))
            return new ModMigrationResult(false, "The source archive could not be found.");

        var outputDirectory = Path.Combine(Path.GetDirectoryName(sourcePath)!, ".momi-migrations");
        var outputPath = Path.Combine(
            outputDirectory,
            Path.GetFileNameWithoutExtension(sourcePath) + "-schema2.zip");
        if (File.Exists(outputPath))
            return new ModMigrationResult(false, $"Migrated package already exists: {outputPath}");

        var temporaryPath = outputPath + $".{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(outputDirectory);
            File.WriteAllText(
                Path.Combine(outputDirectory, "README.txt"),
                "MOMI schema migrations are created here so they are not installed beside their source packages.");

            using (var output = ZipFile.Open(temporaryPath, ZipArchiveMode.Create))
            {
                foreach (var sourceFile in mod.GetAllFiles("").Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    var entryName = sourceFile.Replace('\\', '/').TrimStart('/');
                    var entry = output.CreateEntry(entryName, CompressionLevel.Optimal);
                    using var destination = entry.Open();

                    if (Path.GetFileName(entryName).Equals("manifest.json", StringComparison.OrdinalIgnoreCase))
                    {
                        using var writer = new StreamWriter(destination);
                        writer.Write(MigrateJson(mod.ReadFile(sourceFile), deployments));
                    }
                    else if (Path.GetFileName(entryName).Equals("manifest.toml", StringComparison.OrdinalIgnoreCase))
                    {
                        using var writer = new StreamWriter(destination);
                        writer.Write(MigrateToml(mod.ReadFile(sourceFile), deployments));
                    }
                    else
                    {
                        using var source = mod.ReadFileAsStream(sourceFile);
                        source.CopyTo(destination);
                    }
                }
            }

            File.Move(temporaryPath, outputPath);
            return new ModMigrationResult(true,
                $"Created a schema-{ModDeploymentSchema.CurrentManifestVersion} package at {outputPath}. " +
                "The source archive was not changed; replace it with the migrated ZIP after review.");
        }
        catch (Exception exception)
        {
            return new ModMigrationResult(false, $"Migration failed: {exception.Message}");
        }
        finally
        {
            try { File.Delete(temporaryPath); }
            catch { /* Best-effort cleanup only. */ }
        }
    }

    private static string MigrateJson(string content, IReadOnlyCollection<string> deployments)
    {
        var manifest = JObject.Parse(content);
        manifest["manifestVersion"] = ModDeploymentSchema.CurrentManifestVersion;
        manifest["deployments"] = new JArray(deployments);
        return manifest.ToString();
    }

    private static string MigrateToml(string content, IReadOnlyCollection<string> deployments)
    {
        var manifest = TomlSerializer.Deserialize<TomlTable>(content)
                       ?? throw new FormatException("The TOML manifest is empty.");
        manifest["manifestVersion"] = ModDeploymentSchema.CurrentManifestVersion;
        var values = new TomlArray();
        foreach (var deployment in deployments) values.Add(deployment);
        manifest["deployments"] = values;
        return TomlSerializer.Serialize(manifest);
    }
}
