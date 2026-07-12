namespace Garethp.ModsOfMistriaInstallerLib.ModTypes;

public static class ModDeploymentSchema
{
    public const int CurrentManifestVersion = 2;

    public const string Images = "images";
    public const string Toml = "toml";
    public const string Json = "json";
    public const string Points = "points";
    public const string Mist = "mist";
    public const string GmlPatches = "gmlPatches";
    public const string Outfits = "outfits";
    public const string Furniture = "furniture";
    public const string Locations = "locations";

    private static readonly string[] OrderedTypes =
    [
        Images, Toml, Json, Points, Mist, GmlPatches, Outfits, Furniture, Locations
    ];

    public static IReadOnlyList<string> KnownTypes => OrderedTypes;

    public static int GetManifestVersion(IMod mod) =>
        int.TryParse(mod.GetManifestVersion(), out var version) ? version : 1;

    public static bool IsLegacy(IMod mod) => GetManifestVersion(mod) < CurrentManifestVersion;

    public static bool Uses(IMod mod, string deploymentType) =>
        IsLegacy(mod) || mod.GetDeployments().Contains(deploymentType, StringComparer.OrdinalIgnoreCase);

    public static bool UsesAny(IMod mod, params string[] deploymentTypes) =>
        deploymentTypes.Any(type => Uses(mod, type));

    public static List<string> Validate(IMod mod)
    {
        var version = GetManifestVersion(mod);
        if (version > CurrentManifestVersion)
            return [$"Manifest schema {version} is newer than this installer supports."];
        if (version < CurrentManifestVersion) return [];
        if (mod.GetDeployments().Count == 0)
            return ["Manifest schema 2 requires at least one deployment type."];

        var known = KnownTypes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return mod.GetDeployments()
            .Where(type => !known.Contains(type))
            .Select(type => $"Unknown deployment type: {type}.")
            .ToList();
    }

    public static List<string> Detect(IMod mod)
    {
        var detected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var allFiles = mod.GetAllFiles("");

        if (allFiles.Any(path => path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)))
            detected.Add(Images);

        if (allFiles.Any(path =>
                path.EndsWith(".toml", StringComparison.OrdinalIgnoreCase) &&
                !FileName(path).Equals("manifest.toml", StringComparison.OrdinalIgnoreCase) &&
                !RelativePath(mod, path).StartsWith("momi/", StringComparison.OrdinalIgnoreCase)))
            detected.Add(Toml);

        if (allFiles.Any(path =>
                path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) &&
                !FileName(path).Equals("manifest.json", StringComparison.OrdinalIgnoreCase)))
            detected.Add(Json);

        if (mod.FolderExists("points")) detected.Add(Points);
        if (allFiles.Any(path => path.EndsWith(".mist", StringComparison.OrdinalIgnoreCase)))
            detected.Add(Mist);
        if (mod.GetGmlPatches().Count > 0) detected.Add(GmlPatches);
        if (mod.FolderExists("momi/outfit")) detected.Add(Outfits);
        if (mod.FolderExists("momi/furniture")) detected.Add(Furniture);
        if (mod.FolderExists("momi/locations")) detected.Add(Locations);

        return OrderedTypes.Where(detected.Contains).ToList();
    }

    public static List<string> FindUnreferencedGmlFiles(IMod mod)
    {
        var referenced = mod.GetGmlPatches()
            .SelectMany(patch => new[] { patch.AnchorFile, patch.ContentFile })
            .Select(Normalize)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return mod.GetAllFiles(".gml")
            .Select(path => RelativePath(mod, path))
            .Where(path => !referenced.Contains(Normalize(path)))
            .ToList();
    }

    private static string FileName(string path) => Path.GetFileName(path.Replace('\\', '/'));

    private static string RelativePath(IMod mod, string path)
    {
        var basePath = Normalize(mod.GetBasePath()).TrimEnd('/');
        var normalized = Normalize(path);
        return basePath.Length > 0 && normalized.StartsWith(basePath + '/', StringComparison.OrdinalIgnoreCase)
            ? normalized[(basePath.Length + 1)..]
            : normalized;
    }

    private static string Normalize(string path) => path.Replace('\\', '/').TrimStart('/');
}
