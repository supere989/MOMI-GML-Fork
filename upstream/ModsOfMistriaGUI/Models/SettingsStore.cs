using System.Text.Json;

namespace Garethp.ModsOfMistriaGUI.Models;

public static class SettingsStore
{
    private const string DirectoryName = "MOMI-GML-Edition";
    private const string LegacyDirectoryName = "MOMI-GML-Fork";
    private const string FileName = "settings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static string GetSettingsPath()
    {
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localData))
            localData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");

        return Path.Combine(localData, DirectoryName, FileName);
    }

    public static Settings Load(string? path = null)
    {
        if (path is null)
        {
            path = GetSettingsPath();
            if (!File.Exists(path))
            {
                var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrWhiteSpace(localData))
                    localData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
                var legacyPath = Path.Combine(localData, LegacyDirectoryName, FileName);
                if (File.Exists(legacyPath)) path = legacyPath;
            }
        }
        if (!File.Exists(path)) return new Settings();

        try
        {
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), JsonOptions)
                   ?? new Settings();
        }
        catch (JsonException)
        {
            return new Settings();
        }
        catch (IOException)
        {
            return new Settings();
        }
        catch (UnauthorizedAccessException)
        {
            return new Settings();
        }
    }

    public static bool TrySave(Settings settings, string? path = null)
    {
        path ??= GetSettingsPath();
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(temporaryPath, path, true);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        finally
        {
            try { File.Delete(temporaryPath); }
            catch { /* Best-effort cleanup only. */ }
        }
    }
}
