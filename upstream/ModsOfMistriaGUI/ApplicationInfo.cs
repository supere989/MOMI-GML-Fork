using System.Reflection;

namespace Garethp.ModsOfMistriaGUI;

public static class ApplicationInfo
{
    public const string ProductName = "MOMI - GML Edition";

    public static string Version { get; } = GetVersion();

    public static string WindowTitle => $"{ProductName} v{Version} (Experimental)";

    public static string VersionLabel => $"Version {Version}";

    private static string GetVersion()
    {
        var assembly = typeof(ApplicationInfo).Assembly;
        var informational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
            return informational.Split('+')[0];

        return assembly.GetName().Version?.ToString(3) ?? "unknown";
    }
}
