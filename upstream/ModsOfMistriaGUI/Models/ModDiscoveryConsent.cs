namespace Garethp.ModsOfMistriaGUI.Models;

public static class ModDiscoveryConsent
{
    public static bool ShouldPrompt(Settings settings) =>
        !settings.ModDiscoveryEnabled && !settings.ModDiscoveryPromptShown;

    public static void RecordChoice(Settings settings, bool enabled)
    {
        settings.ModDiscoveryPromptShown = true;
        settings.ModDiscoveryEnabled = enabled;
    }
}
