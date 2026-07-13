using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Garethp.ModsOfMistriaGUI.Models;
using Garethp.ModsOfMistriaInstallerLib;

namespace Garethp.ModsOfMistriaGUI.ViewModels;

internal enum Pages
{
    GettingStarted,
    Modlist,
    ImportMods
}

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly Settings _settings;
    private readonly bool _persistSettings;

    private readonly Dictionary<Pages, PageViewBase> _pages;

    public string WindowTitle => ApplicationInfo.WindowTitle;

    public string VersionText => ApplicationInfo.VersionLabel;

    public bool CanNavigate => _settings.ValidMistriaLocation() && _settings.ValidModsLocation();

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

            if (!_persistSettings || string.IsNullOrWhiteSpace(_settings.ConfigLocation))
                _settings.ConfigLocation = MistriaLocator.GetGameConfigDirectories().FirstOrDefault() ?? "";
        }

        MistriaLocator.GameConfigLocationOverride = _settings.ConfigLocation;

        _pages = new Dictionary<Pages, PageViewBase>();
        var modlistPage = new ModlistPageViewModel(_settings);
        _pages.Add(Pages.GettingStarted, new GettingStartedPageViewModel(_settings));
        _pages.Add(Pages.Modlist, modlistPage);
        _pages.Add(Pages.ImportMods, new ImportModsPageViewModel(
            _settings,
            modlistPage,
            () => CurrentPage = _pages[Pages.Modlist]));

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
            MistriaLocator.GameConfigLocationOverride = _settings.ConfigLocation;
            OnPropertyChanged(nameof(CanNavigate));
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

    [RelayCommand]
    private void ShowModlist()
    {
        if (!CanNavigate) return;
        CurrentPage = _pages[Pages.Modlist];
    }

    [RelayCommand]
    private void ShowImportMods()
    {
        if (!CanNavigate) return;
        var importPage = (ImportModsPageViewModel)_pages[Pages.ImportMods];
        CurrentPage = importPage;
        _ = importPage.DetectAvailableModsAsync();
    }

    private void StartRestartMonitor()
    {
        _restartMonitor?.Stop();
        if (string.IsNullOrEmpty(_settings.MistriaLocation)) return;
        _restartMonitor = new GameRestartMonitor(_settings.MistriaLocation);
        _restartMonitor.Start();
    }
}
