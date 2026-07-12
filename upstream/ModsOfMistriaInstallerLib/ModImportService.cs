using Garethp.ModsOfMistriaInstallerLib.ModTypes;

namespace Garethp.ModsOfMistriaInstallerLib;

public sealed record ModImportPackage(
    string SourcePath,
    string FileName,
    string ModId,
    string Name,
    string Author,
    string Version);

public static class ModImportService
{
    public static ModImportPackage InspectZip(string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            throw new InvalidDataException("A mod ZIP path is required.");

        var fullPath = Path.GetFullPath(sourcePath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("The selected mod ZIP does not exist.", fullPath);
        if (!Path.GetExtension(fullPath).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"The selected file is not a ZIP package: {fullPath}");

        ZipMod? mod;
        try
        {
            mod = ZipMod.FromZipFile(fullPath);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException)
        {
            throw new InvalidDataException($"Unable to read mod ZIP '{Path.GetFileName(fullPath)}'.", exception);
        }

        if (mod is null)
            throw new InvalidDataException(
                $"Mod ZIP '{Path.GetFileName(fullPath)}' must contain exactly one manifest.json or manifest.toml.");

        using (mod)
        {
            var validation = mod.Validate();
            if (validation.Errors.Count > 0)
            {
                throw new InvalidDataException(
                    $"Mod ZIP '{Path.GetFileName(fullPath)}' is invalid:\n" +
                    string.Join("\n", validation.Errors.Select(error => $"• {error.Message}")));
            }

            if (string.IsNullOrWhiteSpace(mod.GetId()))
                throw new InvalidDataException($"Mod ZIP '{Path.GetFileName(fullPath)}' has no usable identity.");

            return new ModImportPackage(
                fullPath,
                Path.GetFileName(fullPath),
                mod.GetId(),
                mod.GetName(),
                mod.GetAuthor(),
                mod.GetVersion());
        }
    }

    public static IReadOnlyList<ModImportPackage> ImportZipFiles(
        IEnumerable<string> sourcePaths,
        string modsLocation)
    {
        if (string.IsNullOrWhiteSpace(modsLocation))
            throw new DirectoryNotFoundException("Select a mods folder before importing packages.");

        var destinationRoot = Path.GetFullPath(modsLocation);
        if (!Directory.Exists(destinationRoot))
            throw new DirectoryNotFoundException($"The configured mods folder does not exist: {destinationRoot}");

        var packages = sourcePaths.Select(InspectZip).ToList();
        if (packages.Count == 0)
            throw new InvalidOperationException("Select at least one mod ZIP to import.");

        var duplicateFile = packages
            .GroupBy(package => package.FileName, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateFile is not null)
            throw new InvalidDataException($"More than one selected ZIP is named '{duplicateFile.Key}'.");

        var duplicateId = packages
            .GroupBy(package => package.ModId, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateId is not null)
            throw new InvalidDataException($"More than one selected ZIP declares mod ID '{duplicateId.Key}'.");

        RejectConflictingInstalledMods(packages, destinationRoot);

        foreach (var package in packages)
        {
            var destination = Path.Combine(destinationRoot, package.FileName);
            if (PathsEqual(package.SourcePath, destination)) continue;
            if (File.Exists(destination))
            {
                throw new IOException(
                    $"A package named '{package.FileName}' already exists in the mods folder. " +
                    "Remove it from Manage Mods before importing a replacement.");
            }

            var temporary = $"{destination}.{Guid.NewGuid():N}.tmp";
            try
            {
                File.Copy(package.SourcePath, temporary, false);
                File.Move(temporary, destination, false);
            }
            finally
            {
                try { File.Delete(temporary); }
                catch { /* Best-effort cleanup only. */ }
            }
        }

        return packages;
    }

    private static void RejectConflictingInstalledMods(
        IReadOnlyCollection<ModImportPackage> packages,
        string modsLocation)
    {
        var existing = MistriaLocator.GetMods("", modsLocation);
        try
        {
            foreach (var package in packages)
            {
                var conflict = existing.FirstOrDefault(mod =>
                    mod.GetId().Equals(package.ModId, StringComparison.OrdinalIgnoreCase) &&
                    !PathsEqual(mod.GetLocation(), package.SourcePath));

                if (conflict is not null)
                {
                    throw new InvalidDataException(
                        $"'{package.Name}' is already managed from '{conflict.GetLocation()}'. " +
                        "Remove the existing copy before importing another package with the same mod ID.");
                }
            }
        }
        finally
        {
            foreach (var disposable in existing.OfType<IDisposable>()) disposable.Dispose();
        }
    }

    private static bool PathsEqual(string first, string second) =>
        Path.GetFullPath(first).Equals(
            Path.GetFullPath(second),
            OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal);
}
