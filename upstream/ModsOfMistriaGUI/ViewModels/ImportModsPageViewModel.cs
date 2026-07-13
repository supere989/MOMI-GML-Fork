using System.Collections.ObjectModel;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Garethp.ModsOfMistriaGUI.Models;
using Garethp.ModsOfMistriaInstallerLib;

namespace Garethp.ModsOfMistriaGUI.ViewModels;

public partial class ImportModsPageViewModel : PageViewBase
{
    private readonly Settings _settings;
    private readonly ModlistPageViewModel _modlistPage;
    private readonly Action _showModlist;

    public ImportModsPageViewModel(
        Settings settings,
        ModlistPageViewModel modlistPage,
        Action showModlist)
    {
        _settings = settings;
        _modlistPage = modlistPage;
        _showModlist = showModlist;
        _settings.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(Settings.MistriaLocation) or nameof(Settings.ModsLocation))
            {
                OnPropertyChanged(nameof(ModsLocation));
                OnPropertyChanged(nameof(CanImport));
            }

            if (args.PropertyName == nameof(Settings.ModDiscoveryEnabled))
            {
                OnPropertyChanged(nameof(ModDiscoveryEnabled));
                OnPropertyChanged(nameof(DetectionEmptyText));
                DetectAvailableModsCommand.NotifyCanExecuteChanged();
            }
        };
        _modlistPage.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ModlistPageViewModel.CurrentProfile))
                OnPropertyChanged(nameof(CurrentProfile));
        };
    }

    public ObservableCollection<ModImportItem> Packages { get; } = [];

    public ObservableCollection<ModImportItem> DetectedPackages { get; } = [];

    public string ModsLocation => _settings.ModsLocation;

    public string CurrentProfile => _modlistPage.CurrentProfile;

    public bool CanImport => _settings.ValidMistriaLocation() && _settings.ValidModsLocation();

    public bool ModDiscoveryEnabled
    {
        get => _settings.ModDiscoveryEnabled;
        set
        {
            if (_settings.ModDiscoveryEnabled == value) return;
            _settings.ModDiscoveryEnabled = value;
            _settings.ModDiscoveryPromptShown = true;

            if (value)
            {
                Status = "Local mod detection enabled. Select Scan Now to look for packages.";
            }
            else
            {
                DetectedPackages.Clear();
                Status = "Local mod detection is off. Browse ZIPs remains available.";
            }
        }
    }

    public string DetectionEmptyText => ModDiscoveryEnabled
        ? "No available mod packages detected."
        : "Local mod detection is off.";

    [ObservableProperty] private string _status = "Select one or more MOMI-compatible ZIP packages.";

    [ObservableProperty] private string _error = "";

    [ObservableProperty] private bool _isDeploying;

    [ObservableProperty] private bool _isDetecting;

    public async Task DetectAvailableModsAsync()
    {
        if (IsDetecting || !ModDiscoveryEnabled)
        {
            if (!ModDiscoveryEnabled)
            {
                DetectedPackages.Clear();
                Status = "Local mod detection is off. Browse ZIPs remains available.";
            }
            return;
        }

        IsDetecting = true;
        Error = "";
        Status = "Looking for MOMI-compatible mod packages…";

        try
        {
            var locations = ModDiscoveryService.GetCommonSearchLocations(_settings.MistriaLocation);
            var result = await Task.Run(() => ModDiscoveryService.Discover(
                locations,
                _settings.ModsLocation));
            var manualIds = Packages.Select(item => item.Package.ModId)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                DetectedPackages.Clear();
                foreach (var package in result.Packages.Where(package => !manualIds.Contains(package.ModId)))
                    DetectedPackages.Add(new ModImportItem(package));

                Status = DetectedPackages.Count == 0
                    ? $"No available mods detected in {result.LocationsScanned} common location{(result.LocationsScanned == 1 ? "" : "s")}."
                    : $"Detected {DetectedPackages.Count} available mod{(DetectedPackages.Count == 1 ? "" : "s")} in common locations.";
            });
        }
        catch (Exception exception)
        {
            Error = exception.Message;
            Status = "Mod detection was not completed.";
        }
        finally
        {
            IsDetecting = false;
        }
    }

    private bool CanDetectAvailableMods() => ModDiscoveryEnabled && !IsDetecting;

    partial void OnIsDetectingChanged(bool value) =>
        DetectAvailableModsCommand.NotifyCanExecuteChanged();

    [RelayCommand(CanExecute = nameof(CanDetectAvailableMods))]
    private Task DetectAvailableMods() => DetectAvailableModsAsync();

    [RelayCommand]
    private async Task BrowseZipFiles()
    {
        var topLevel = App.TopLevel;
        if (topLevel is null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select Mod ZIP Packages",
            AllowMultiple = true,
            FileTypeFilter =
            [
                new FilePickerFileType("Mod ZIP packages")
                {
                    Patterns = ["*.zip"]
                }
            ]
        });

        Error = "";
        var added = 0;
        foreach (var file in files)
        {
            var path = file.TryGetLocalPath();
            if (path is null) continue;
            if (Packages.Any(item => PathsEqual(item.SourcePath, path)) ||
                DetectedPackages.Any(item => PathsEqual(item.SourcePath, path))) continue;

            try
            {
                var package = await Task.Run(() => ModImportService.InspectZip(path));
                foreach (var detected in DetectedPackages
                             .Where(item => item.Package.ModId.Equals(package.ModId, StringComparison.OrdinalIgnoreCase))
                             .ToList())
                    DetectedPackages.Remove(detected);
                Packages.Add(new ModImportItem(package));
                added++;
            }
            catch (Exception exception)
            {
                Error = string.IsNullOrEmpty(Error)
                    ? exception.Message
                    : $"{Error}\n{exception.Message}";
            }
        }

        Status = added == 0
            ? "No new packages were added."
            : $"Added {added} package{(added == 1 ? "" : "s")} for review.";
    }

    [RelayCommand]
    private void RemovePackage(ModImportItem item)
    {
        Packages.Remove(item);
        Status = Packages.Count == 0
            ? "Select one or more MOMI-compatible ZIP packages."
            : $"{Packages.Count} package{(Packages.Count == 1 ? "" : "s")} ready.";
    }

    [RelayCommand]
    private void ClearPackages()
    {
        Packages.Clear();
        Error = "";
        Status = "Select one or more MOMI-compatible ZIP packages.";
    }

    [RelayCommand]
    private async Task InstallSelected()
    {
        if (IsDeploying) return;
        if (!CanImport)
        {
            Error = "Select valid game and mods folders before importing packages.";
            return;
        }

        var selected = DetectedPackages.Concat(Packages)
            .Where(item => item.IsSelected)
            .GroupBy(item => item.Package.ModId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
        if (selected.Count == 0)
        {
            Error = "Select at least one package to install.";
            return;
        }

        IsDeploying = true;
        Error = "";
        Status = "Validating and importing packages…";

        try
        {
            var imported = await Task.Run(() => ModImportService.ImportZipFiles(
                selected.Select(item => item.SourcePath),
                _settings.ModsLocation));

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                _modlistPage.EnableImportedModsAndDeploy(imported.Select(package => package.ModId));
                Packages.Clear();
                DetectedPackages.Clear();
                Status = $"Imported {imported.Count} package{(imported.Count == 1 ? "" : "s")}. Deployment started.";
                _showModlist();
            });
        }
        catch (Exception exception)
        {
            Error = exception.Message;
            Status = "Import was not completed.";
        }
        finally
        {
            IsDeploying = false;
        }
    }

    private static bool PathsEqual(string first, string second) =>
        Path.GetFullPath(first).Equals(
            Path.GetFullPath(second),
            OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal);
}
