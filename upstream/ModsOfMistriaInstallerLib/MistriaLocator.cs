using System.Runtime.InteropServices;
using Garethp.ModsOfMistriaInstallerLib.Lang;
using Garethp.ModsOfMistriaInstallerLib.ModTypes;
using Newtonsoft.Json.Linq;

namespace Garethp.ModsOfMistriaInstallerLib;

public class MistriaLocator
{
    /// <summary>
    /// Optional GUI-selected config directory. Command-line/environment overrides
    /// still take precedence so isolated test runs remain deterministic.
    /// </summary>
    public static string? GameConfigLocationOverride { get; set; }

    public static string? GetMistriaLocation()
    {
        var configuredLocation = Environment.GetEnvironmentVariable("MOMI_GAME_PATH");
        if (!string.IsNullOrWhiteSpace(configuredLocation))
        {
            var fullConfiguredLocation = Path.GetFullPath(configuredLocation.Trim().Trim('"'));
            if (!Directory.Exists(fullConfiguredLocation) ||
                !File.Exists(Path.Combine(fullConfiguredLocation, "Maybe.toml")))
            {
                throw new DirectoryNotFoundException(
                    $"MOMI_GAME_PATH does not identify a Fields of Mistria installation: {fullConfiguredLocation}");
            }

            return fullConfiguredLocation;
        }

        var steamLocations = GetSteamLocations();
        steamLocations
            .Select(location => Path.Combine(location, "common", "Fields of Mistria"))
            .ToList()
            .ForEach(location =>
            {
                Logger.Log(Resources.CoreLookingForMistriaAt, Path.Combine(location, "Maybe.toml"));
            });
        
        Logger.Log(Directory.GetCurrentDirectory());

        var mistriaLocation = steamLocations
            .Where(Path.Exists)
            .Select(location => Path.Combine(location, "common", "Fields of Mistria"))
            .FirstOrDefault(location => Directory.Exists(location) && File.Exists(Path.Combine(location, "Maybe.toml")));
        
        if (mistriaLocation is null)
        {
            var currentDirectory = Directory.GetCurrentDirectory();
            if (File.Exists(Path.Combine(currentDirectory, "Maybe.toml")))
            {
                Logger.Log(Resources.CoreMistriaNotFoundFallback);
                return currentDirectory;
            }
            
            return mistriaLocation;
        }

        return Path.GetFullPath(mistriaLocation);
    }
    
    public static string? GetModsLocation(string? mistriaLocation)
    {
        var configuredLocation = Environment.GetEnvironmentVariable("MOMI_MODS_PATH");
        if (!string.IsNullOrWhiteSpace(configuredLocation))
        {
            var fullConfiguredLocation = Path.GetFullPath(configuredLocation.Trim().Trim('"'));
            if (!Directory.Exists(fullConfiguredLocation))
            {
                throw new DirectoryNotFoundException(
                    $"MOMI_MODS_PATH does not identify an existing mods directory: {fullConfiguredLocation}");
            }

            return fullConfiguredLocation;
        }

        var possibleLocations = new List<string>();
        if (mistriaLocation is not null && File.Exists(Path.Combine(mistriaLocation, "Maybe.toml")))
        {
            possibleLocations.Add(Path.Combine(mistriaLocation, "mods"));
            possibleLocations.Add(Path.Combine(mistriaLocation, "Mods"));
        }
        
        possibleLocations.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "mistria-mods"));
        possibleLocations.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Mistria-Mods"));

        return possibleLocations
            .Where(location => Directory.Exists(location))
            .Where(location => !RuntimeInformation.IsOSPlatform(OSPlatform.Linux) || !new FileInfo(location).Attributes.HasFlag(FileAttributes.ReparsePoint))
            .Select(location => Path.GetFullPath(location))
            .FirstOrDefault();
    }

    /// <summary>
    /// Returns every FieldsOfMistria AppData directory that contains a saves folder
    /// (e.g. %LOCALAPPDATA%\FieldsOfMistria\beta\). Falls back to the root directory
    /// if no branch subdirectory is found.
    /// </summary>
    public static IEnumerable<string> GetGameConfigDirectories()
    {
        var configuredLocation = Environment.GetEnvironmentVariable("MOMI_CONFIG_PATH");
        if (string.IsNullOrWhiteSpace(configuredLocation))
            configuredLocation = GameConfigLocationOverride;
        if (!string.IsNullOrWhiteSpace(configuredLocation))
        {
            var fullConfiguredLocation = Path.GetFullPath(configuredLocation.Trim().Trim('"'));
            if (!Directory.Exists(fullConfiguredLocation))
            {
                throw new DirectoryNotFoundException(
                    $"The configured game config path does not identify an existing directory: {fullConfiguredLocation}");
            }

            yield return fullConfiguredLocation;
            yield break;
        }

        var roots = new List<string>
        {
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FieldsOfMistria")
        };

        if (OperatingSystem.IsMacOS())
            roots.AddRange(GetMacBottleConfigRoots());

        var comparer = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;

        foreach (var root in roots.Where(Directory.Exists).Distinct(comparer))
        {
            foreach (var directory in ExpandGameConfigRoot(root))
                yield return directory;
        }
    }

    private static IEnumerable<string> ExpandGameConfigRoot(string root)
    {
        List<string> withSaves;
        try
        {
            withSaves = Directory.GetDirectories(root)
                .Where(directory => Directory.Exists(Path.Combine(directory, "saves")))
                .ToList();
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            yield break;
        }

        if (withSaves.Count > 0)
        {
            foreach (var directory in withSaves) yield return directory;
        }
        else
        {
            yield return root;
        }
    }

    public static string? GetWineLocation()
    {
        var steamLocations = GetSteamLocations().Where(Directory.Exists).ToList();

        List<string> protonLocations = [];
        
        steamLocations.ForEach(location =>
        {
            var common = Path.Combine(location, "common");
            if (!Directory.Exists(common)) return;

            var children = Directory
                .GetDirectories(common)
                .Where(Directory.Exists)
                .Where(it => Path.GetFileName(it).Contains("Proton"))
                .Where(it => File.Exists(Path.Combine(it, "files/bin/wine64")))
                .Select(it => Path.Combine(it, "files/bin/wine64"))
                .ToList();

            protonLocations.AddRange(children);
        });

        return protonLocations.FirstOrDefault(); 
    }
    
    private static IEnumerable<string> GetSteamLocations()
    {
        var locations = new List<string>
        {
            @"C:\Program Files (x86)\Steam\steamapps\",
            @"C:\Program Files\Steam\steamapps\",
            $"{Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)}/steam/steam/steamapps/",
            $"{Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)}/snap/steam/common/.local/share/Steam/steamapps/",
            $"{Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)}/.local/share/Steam/steamapps/",
            $"{Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)}/.steam/debian-installation/steamapps/",
            $"{Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)}/Library/Application Support/CrossOver/Bottles/Steam/drive_c/Program Files (x86)/Steam/steamapps"
        };

        if (OperatingSystem.IsMacOS())
        {
            locations.AddRange(GetMacBottleDirectories().SelectMany(bottle => new[]
            {
                Path.Combine(bottle, "drive_c", "Program Files (x86)", "Steam", "steamapps"),
                Path.Combine(bottle, "drive_c", "Program Files", "Steam", "steamapps")
            }));
        }

        var drivePotentialLocations = new List<string>
        {
            "SteamLibrary/steamapps/",
            "Steam/steamapps/",
            "Program Files/Steam/steamapps/",
            "Program Files (x86)/Steam/steamapps/",
            "Program Files/SteamLibrary/steamapps/",
            "Program Files (x86)/SteamLibrary/steamapps/"
        };
        
        DriveInfo.GetDrives().ToList().ForEach(drive =>
        {
            locations.AddRange(drivePotentialLocations.Select(location => Path.GetFullPath($@"{drive.RootDirectory.Name}/{location}")));
        });
        
        return locations
            .ToList();
    }

    private static IEnumerable<string> GetMacBottleConfigRoots()
    {
        foreach (var bottle in GetMacBottleDirectories())
        {
            var usersRoot = Path.Combine(bottle, "drive_c", "users");
            if (!Directory.Exists(usersRoot)) continue;

            IEnumerable<string> users;
            try { users = Directory.GetDirectories(usersRoot); }
            catch (Exception exception) when (exception is UnauthorizedAccessException or IOException) { continue; }

            foreach (var user in users)
            {
                var config = Path.Combine(user, "AppData", "Local", "FieldsOfMistria");
                if (Directory.Exists(config)) yield return config;
            }
        }
    }

    private static IEnumerable<string> GetMacBottleDirectories()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var bottleRoots = new[]
        {
            Path.Combine(home, "Library", "Application Support", "CrossOver", "Bottles"),
            Path.Combine(home, "Library", "Application Support", "com.isaacmarovitz.Whisky", "Bottles"),
            Path.Combine(home, "Library", "Containers", "com.isaacmarovitz.Whisky", "Bottles"),
            Path.Combine(home, "Library", "Containers", "com.isaacmarovitz.Whisky", "Data",
                "Library", "Application Support", "com.isaacmarovitz.Whisky", "Bottles")
        };

        foreach (var root in bottleRoots.Where(Directory.Exists))
        {
            string[] bottles;
            try { bottles = Directory.GetDirectories(root); }
            catch (Exception exception) when (exception is UnauthorizedAccessException or IOException) { continue; }

            foreach (var bottle in bottles) yield return bottle;
        }
    }

    public static List<IMod> GetMods(string mistriaLocation, string modsLocation)
    {
        var folderMods = Directory
            .GetDirectories(modsLocation)
            .Where(folder => FolderMod.GetModLocation(folder) is not null)
            .Select(location => FolderMod.FromManifest(Path.Combine(FolderMod.GetModLocation(location)!)));

        IEnumerable<IMod> zipMods = Directory.GetFiles(modsLocation, "*.zip")
            .Select(ZipMod.FromZipFile)
            .Where(zipMod => zipMod is not null)!;

        IEnumerable<IMod> rarMods = Directory.GetFiles(modsLocation, "*.rar")
            .Select(RarMod.FromRarFile)
            .Where(mod => mod is not null)!;

        var mods = new List<IMod>();
        mods.AddRange(folderMods);
        mods.AddRange(zipMods);
        mods.AddRange(rarMods);

        mods = mods.OrderBy(mod => mod.GetName()).ToList();
        
        mods.ForEach(mod => mod.Validate());
        
        try
        {
            var installedMods = new List<string>();

            // I might just be dum but I don't think we have a checksums.json anymore.
        }
        catch (Exception e)
        {
            // Ignored
        }

        return mods;
    }
}
