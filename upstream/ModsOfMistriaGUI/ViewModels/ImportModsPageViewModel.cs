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
        _settings.PropertyChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(ModsLocation));
            OnPropertyChanged(nameof(CanImport));
        };
        _modlistPage.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ModlistPageViewModel.CurrentProfile))
                OnPropertyChanged(nameof(CurrentProfile));
        };
    }

    public ObservableCollection<ModImportItem> Packages { get; } = [];

    public string ModsLocation => _settings.ModsLocation;

    public string CurrentProfile => _modlistPage.CurrentProfile;

    public bool CanImport => _settings.ValidMistriaLocation() && _settings.ValidModsLocation();

    [ObservableProperty] private string _status = "Select one or more MOMI-compatible ZIP packages.";

    [ObservableProperty] private string _error = "";

    [ObservableProperty] private bool _isDeploying;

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
            if (Packages.Any(item => PathsEqual(item.SourcePath, path))) continue;

            try
            {
                var package = await Task.Run(() => ModImportService.InspectZip(path));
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
    private async Task DeploySelected()
    {
        if (IsDeploying) return;
        if (!CanImport)
        {
            Error = "Select valid game and mods folders before importing packages.";
            return;
        }

        var selected = Packages.Where(item => item.IsSelected).ToList();
        if (selected.Count == 0)
        {
            Error = "Select at least one package to deploy.";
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
