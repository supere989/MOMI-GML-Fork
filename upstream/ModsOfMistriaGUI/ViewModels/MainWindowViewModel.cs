using CommunityToolkit.Mvvm.ComponentModel;
using Garethp.ModsOfMistriaGUI.Models;
using Garethp.ModsOfMistriaInstallerLib;

namespace Garethp.ModsOfMistriaGUI.ViewModels;

internal enum Pages
{
    GettingStarted,
    Modlist
}

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly Settings _settings;
    private readonly bool _persistSettings;

    private readonly Dictionary<Pages, PageViewBase> _pages;

    private GameRestartMonitor? _restartMonitor;

    [ObservableProperty] private PageViewBase _currentPage;

    public MainWindowViewModel() : this(null, !HasRuntimePathOverrides(), true)
    {
    }

    public MainWindowViewModel(Settings settings, bool persistSettings = false)
        : this(settings, persistSettings, false)
    {
    }

    private MainWindowViewModel(Settings? initialSettings, bool persistSettings, bool autoDetect)
    {
        _persistSettings = persistSettings;
        _settings = initialSettings ?? (_persistSettings ? SettingsStore.Load() : new Settings());

        if (autoDetect)
        {
            var detectedMistriaLocation = MistriaLocator.GetMistriaLocation() ?? "";
            if (!_persistSettings || string.IsNullOrWhiteSpace(_settings.MistriaLocation))
                _settings.MistriaLocation = detectedMistriaLocation;

            if (!_persistSettings || string.IsNullOrWhiteSpace(_settings.ModsLocation))
                _settings.ModsLocation = MistriaLocator.GetModsLocation(_settings.MistriaLocation) ?? "";
        }

        _pages = new Dictionary<Pages, PageViewBase>
        {
            { Pages.GettingStarted , new GettingStartedPageViewModel(_settings) },
            { Pages.Modlist, new ModlistPageViewModel(_settings) }
        };

        if (!_settings.ValidMistriaLocation() || !_settings.ValidModsLocation())
        {
            CurrentPage = _pages[Pages.GettingStarted];
        }
        else
        {
            CurrentPage = _pages[Pages.Modlist];
        }

        _settings.PropertyChanged += (_, _) =>
        {
            if (_persistSettings)
                SettingsStore.TrySave(_settings);

            if (!_settings.ValidMistriaLocation() || !_settings.ValidModsLocation()) return;
            CurrentPage = _pages[Pages.Modlist];
            StartRestartMonitor();
        };

        if (_persistSettings)
            SettingsStore.TrySave(_settings);

        StartRestartMonitor();
    }

    private static bool HasRuntimePathOverrides() =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MOMI_GAME_PATH")) ||
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MOMI_MODS_PATH")) ||
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MOMI_CONFIG_PATH"));

    private void StartRestartMonitor()
    {
        _restartMonitor?.Stop();
        if (string.IsNullOrEmpty(_settings.MistriaLocation)) return;
        _restartMonitor = new GameRestartMonitor(_settings.MistriaLocation);
        _restartMonitor.Start();
    }
}
