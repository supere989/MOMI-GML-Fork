namespace Garethp.ModsOfMistriaInstallerLib;

/// <summary>
/// Applies fork-specific path overrides before automatic Steam or AppData discovery occurs.
/// </summary>
public static class ForkRuntimeOptions
{
    public static void Apply(string[] args)
    {
        ApplyOption(args, "--game-dir", "MOMI_GAME_PATH");
        ApplyOption(args, "--mods-dir", "MOMI_MODS_PATH");
        ApplyOption(args, "--config-dir", "MOMI_CONFIG_PATH");

        var overrides = new[] { "MOMI_GAME_PATH", "MOMI_MODS_PATH", "MOMI_CONFIG_PATH" }
            .Select(Environment.GetEnvironmentVariable)
            .ToArray();

        if (overrides.Any(value => !string.IsNullOrWhiteSpace(value)) &&
            overrides.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException(
                "Isolated path overrides are all-or-none: supply game, mods, and config directories together.");
        }
    }

    private static void ApplyOption(string[] args, string option, string environmentVariable)
    {
        var indexes = args
            .Select((value, index) => (value, index))
            .Where(item => string.Equals(item.value, option, StringComparison.OrdinalIgnoreCase))
            .Select(item => item.index)
            .ToList();

        if (indexes.Count == 0)
            return;

        if (indexes.Count > 1)
            throw new ArgumentException($"Option {option} may only be specified once.");

        var index = indexes[0];
        if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            throw new ArgumentException($"Option {option} requires a directory path.");

        Environment.SetEnvironmentVariable(environmentVariable, args[index + 1]);
    }
}
