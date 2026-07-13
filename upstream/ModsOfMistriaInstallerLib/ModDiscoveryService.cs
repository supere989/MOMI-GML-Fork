using Garethp.ModsOfMistriaInstallerLib.ModTypes;

namespace Garethp.ModsOfMistriaInstallerLib;

public sealed record ModDiscoveryResult(
    IReadOnlyList<ModImportPackage> Packages,
    int LocationsScanned,
    int ZipFilesInspected);

public static class ModDiscoveryService
{
    private const int DefaultCandidateLimitPerLocation = 250;

    public static IReadOnlyList<string> GetCommonSearchLocations(string? gameLocation = null)
    {
        var locations = new HashSet<string>(PathComparer);
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        AddIfDirectory(locations, Path.Combine(home, "Downloads"));
        AddIfDirectory(locations, Path.Combine(home, "Desktop"));
        AddIfDirectory(locations, Path.Combine(home, "Documents"));
        AddIfDirectory(locations, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), home);
        AddIfDirectory(locations, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), home);
        AddIfDirectory(locations, gameLocation);

        return locations.OrderBy(location => location, PathComparer).ToList();
    }

    public static ModDiscoveryResult Discover(
        IEnumerable<string> searchLocations,
        string? modsLocation,
        int candidateLimitPerLocation = DefaultCandidateLimitPerLocation)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(candidateLimitPerLocation, 1);

        var managedRoot = string.IsNullOrWhiteSpace(modsLocation)
            ? null
            : Path.GetFullPath(modsLocation);
        var managedIds = GetManagedModIds(managedRoot);
        var seenPaths = new HashSet<string>(PathComparer);
        var candidates = new List<string>();
        var locationsScanned = 0;

        foreach (var location in searchLocations
                     .Where(location => !string.IsNullOrWhiteSpace(location))
                     .Select(Path.GetFullPath)
                     .Distinct(PathComparer))
        {
            if (!Directory.Exists(location) || IsWithin(location, managedRoot)) continue;
            locationsScanned++;

            foreach (var candidate in EnumerateZipCandidates(
                         location,
                         managedRoot,
                         candidateLimitPerLocation))
            {
                if (seenPaths.Add(candidate)) candidates.Add(candidate);
            }
        }

        var packages = new List<ModImportPackage>();
        var discoveredIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var candidate in candidates.OrderByDescending(GetLastWriteTimeUtc))
        {
            try
            {
                var package = ModImportService.InspectZip(candidate);
                if (managedIds.Contains(package.ModId) || !discoveredIds.Add(package.ModId)) continue;
                packages.Add(package);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // Downloads and desktop folders contain unrelated ZIP files. Invalid
                // candidates are expected and are simply omitted from discovery.
            }
        }

        return new ModDiscoveryResult(
            packages.OrderBy(package => package.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            locationsScanned,
            candidates.Count);
    }

    private static IEnumerable<string> EnumerateZipCandidates(
        string root,
        string? managedRoot,
        int candidateLimit)
    {
        var candidates = new List<string>();
        candidates.AddRange(TryGetZipFiles(root, candidateLimit));

        foreach (var child in TryGetDirectories(root, 100))
        {
            if (candidates.Count >= candidateLimit) break;
            if (IsWithin(child, managedRoot)) continue;
            candidates.AddRange(TryGetZipFiles(child, candidateLimit - candidates.Count));
        }

        return candidates
            .OrderByDescending(GetLastWriteTimeUtc)
            .Select(Path.GetFullPath);
    }

    private static IReadOnlyCollection<string> GetManagedModIds(string? managedRoot)
    {
        if (managedRoot is null || !Directory.Exists(managedRoot))
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        List<IMod> mods;
        try { mods = MistriaLocator.GetMods("", managedRoot); }
        catch
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        try
        {
            return mods.Select(mod => mod.GetId())
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            foreach (var disposable in mods.OfType<IDisposable>()) disposable.Dispose();
        }
    }

    private static string[] TryGetZipFiles(string directory, int limit)
    {
        try
        {
            return Directory.EnumerateFiles(directory)
                .Where(IsZip)
                .Take(limit)
                .ToArray();
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            return [];
        }
    }

    private static string[] TryGetDirectories(string directory, int limit)
    {
        try { return Directory.EnumerateDirectories(directory).Take(limit).ToArray(); }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            return [];
        }
    }

    private static bool IsZip(string path) =>
        Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase);

    private static DateTime GetLastWriteTimeUtc(string path)
    {
        try { return File.GetLastWriteTimeUtc(path); }
        catch { return DateTime.MinValue; }
    }

    private static bool IsWithin(string path, string? possibleParent)
    {
        if (possibleParent is null) return false;
        var relative = Path.GetRelativePath(possibleParent, Path.GetFullPath(path));
        return relative == "." ||
               (!Path.IsPathRooted(relative) &&
                relative != ".." &&
                !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
    }

    private static void AddIfDirectory(
        ISet<string> locations,
        string? path,
        string? excludedPath = null)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return;
        var fullPath = Path.GetFullPath(path);
        if (excludedPath is not null && PathComparer.Equals(fullPath, Path.GetFullPath(excludedPath))) return;
        locations.Add(fullPath);
    }

    private static StringComparer PathComparer =>
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;
}
