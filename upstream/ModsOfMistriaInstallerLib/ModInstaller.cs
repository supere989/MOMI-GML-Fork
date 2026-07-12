using System.Diagnostics;
using System.IO.Compression;
using Garethp.ModsOfMistriaInstallerLib.Generator;
using Garethp.ModsOfMistriaInstallerLib.Installer;
using Garethp.ModsOfMistriaInstallerLib.Lang;
using Garethp.ModsOfMistriaInstallerLib.ModTypes;
using Garethp.ModsOfMistriaInstallerLib.Utils;

namespace Garethp.ModsOfMistriaInstallerLib;

// Coordinates mod installation and uninstallation.
// Delegates file-type-specific work to Installer subclasses.
public class ModInstaller
{
    private readonly string _fomLocation;
    private readonly string _assetsLocation;
    private readonly string _atlasDirectory;
    private IFileModifier _fileModifier = null!;

    public ModInstaller(string fomLocation, string modsLocation)
    {
        _fomLocation    = fomLocation;
        _assetsLocation = Path.Combine(fomLocation, "assets");
        _atlasDirectory = Path.Combine(_assetsLocation, "atlases");
    }

    public void InstallMods(List<IMod> mods, Action<string, string> reportStatus)
    {
        if (!Directory.Exists(_fomLocation))
            throw new DirectoryNotFoundException(Resources.CoreMistriaLocationDoesNotExist);
        
        if (IsFreshInstall())
        {
            var zipPath = Path.Combine(_fomLocation, "assets.zip");
            if (!File.Exists(zipPath)) return;

            File.Copy(zipPath, Path.Combine(_fomLocation, "assets.bak.zip"), true);
        }
        
        File.Copy(Path.Combine(_fomLocation, "assets.bak.zip"), Path.Combine(_fomLocation, "assets.zip"), true);

        var totalTime = Stopwatch.StartNew();
        try
        {
            using var zipFile = ZipFile.Open(
                Path.Combine(_fomLocation, "assets.zip"),
                ZipArchiveMode.Update);
            _fileModifier = new ZipFileModifier(zipFile);
            _fileModifier.Write("manifest.toml", "");

            // Shared state across all installers for this install session
            IDManager.Reset();
            var fileNameUIDMapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var atlasUtils = new AtlasUtilities(_atlasDirectory, _fileModifier);

            IDManager.CollectUsedIds(atlasUtils.GetAtlases(), _fileModifier);

            // Location pre-pass: merges all mod locations and patches TMX destination_ids
            // before the per-mod loop so that positional LocationIds are globally consistent.
            new LocationInstaller(_fomLocation, _fileModifier).Install(
                mods.Where(mod => ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Locations)),
                reportStatus);

            foreach (var mod in mods)
            {
                var modTimer = Stopwatch.StartNew();
                reportStatus($"Installing {mod.GetName()} {mod.GetVersion()} by {mod.GetAuthor()}", "");

                RunInstallers(mod, fileNameUIDMapping, atlasUtils, reportStatus);

                modTimer.Stop();
                reportStatus($"Finished {mod.GetName()}", modTimer.Elapsed.ToString());
            }

            atlasUtils.Flush();
        }
        catch
        {
            // Never leave a half-installed game archive after a validation or write failure.
            File.Copy(
                Path.Combine(_fomLocation, "assets.bak.zip"),
                Path.Combine(_fomLocation, "assets.zip"),
                true);
            throw;
        }

        GameManifestWriter.Write(mods);
        totalTime.Stop();
        reportStatus(Resources.CoreInstallCompleted, totalTime.Elapsed.ToString());
    }

    public void Uninstall()
    {
        if (File.Exists(Path.Combine(_fomLocation, "assets.bak.zip")))
        {
            File.Copy(Path.Combine(_fomLocation, "assets.bak.zip"), Path.Combine(_fomLocation, "assets.zip"), true);
        }
    }

    // ── Private helpers ────────────────────────────────────────────────────────

    private void RunInstallers(
        IMod mod,
        Dictionary<string, string> fileNameUIDMapping,
        AtlasUtilities atlasUtils,
        Action<string, string> reportStatus)
    {
        // 0. Expand momi/ compact definitions into virtual overlay files
        var generated = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Outfits))
        {
            foreach (var kvp in new OutfitGenerator().Generate(mod))
                generated.TryAdd(kvp.Key, kvp.Value);
        }

        if (ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Furniture))
        {
            foreach (var kvp in new FurnitureGenerator().Generate(mod))
                generated.TryAdd(kvp.Key, kvp.Value);
        }

        var redirects = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Furniture))
            new CompactFurnitureGenerator().Generate(mod, generated, redirects);

        IMod effectiveMod = generated.Count > 0 || redirects.Count > 0
            ? new GeneratedOverlayMod(mod, generated, redirects)
            : mod;

        // 1. Pack images into atlases first so IDs are ready for TOML
        if (ModDeploymentSchema.UsesAny(mod,
                ModDeploymentSchema.Images,
                ModDeploymentSchema.Outfits,
                ModDeploymentSchema.Furniture))
            new ImageInstaller(fileNameUIDMapping, atlasUtils, _fileModifier)
                .Install(effectiveMod, reportStatus);

        // 2. Install TOML files (uses IDs populated above)
        if (ModDeploymentSchema.UsesAny(mod,
                ModDeploymentSchema.Toml,
                ModDeploymentSchema.Outfits,
                ModDeploymentSchema.Furniture))
            new TOMLInstaller(fileNameUIDMapping, _fileModifier)
                .Install(effectiveMod, reportStatus);

        // 3. Install JSON files
        if (ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Json))
            new JSONInstaller(fileNameUIDMapping, _fileModifier)
                .Install(effectiveMod, reportStatus);

        // 4. Install XML files
        if (ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Points))
            new XMLInstaller(fileNameUIDMapping, _fileModifier)
                .Install(effectiveMod, reportStatus);

        // 5. Install MIST files (overwrite)
        if (ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Mist))
            new MISTInstaller(fileNameUIDMapping, _fileModifier)
                .Install(effectiveMod, reportStatus);

        // 6. Apply manifest-declared, anchor-validated GML source patches
        if (ModDeploymentSchema.Uses(mod, ModDeploymentSchema.GmlPatches))
            new GMLPatchInstaller(fileNameUIDMapping, _fileModifier)
                .Install(effectiveMod, reportStatus);

        // 7. Generate data-layer content from momi/ definitions (fiddle, outlines, asset_parts)
        if (ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Outfits))
            new OutfitInstaller(fileNameUIDMapping, _fileModifier)
                .Install(mod, reportStatus);
        
        if (ModDeploymentSchema.Uses(mod, ModDeploymentSchema.Furniture))
            new FurnitureInstaller(fileNameUIDMapping, _fileModifier)
                .Install(mod, reportStatus);

        atlasUtils.SemiFlush();
    }

    private bool IsFreshInstall() {
        var zipFile = ZipFile.Open(Path.Combine(_fomLocation, "assets.zip"), ZipArchiveMode.Read);

        var fresh = zipFile.GetEntry("manifest.toml") == null;
        
        zipFile.Dispose();
        return fresh;
    }
}
