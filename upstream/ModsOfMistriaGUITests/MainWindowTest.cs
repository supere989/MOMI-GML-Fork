using Avalonia;
using Avalonia.Headless.NUnit;
using Garethp.ModsOfMistriaGUI;
using Garethp.ModsOfMistriaGUI.ViewModels;
using Garethp.ModsOfMistriaGUI.Views;
using Garethp.ModsOfMistriaGUI.Models;
using Garethp.ModsOfMistriaGUI.Controls;
using Avalonia.Controls;

namespace ModsOfMistriaGUITests;

public class Tests
{
    [AvaloniaTest]
    public void MainWindowShowsVersionAndNavigation()
    {
        var mainViewModel = new MainWindowViewModel(new Settings());

        // Setup controls:
        var window = new MainWindow() {DataContext = mainViewModel};

        // Open window:
        window.Show();

        var footer = window.FindControl<TextBlock>("VersionFooterText");
        var manageButton = window.FindControl<Button>("ManageModsNavigationButton");
        var importButton = window.FindControl<Button>("ImportModsNavigationButton");

        Assert.That(window.Title, Is.EqualTo(ApplicationInfo.WindowTitle));
        Assert.That(ApplicationInfo.ProductName, Is.EqualTo("MOMI - GML Edition"));
        Assert.That(footer?.Text, Is.EqualTo(ApplicationInfo.VersionLabel));
        Assert.That(manageButton?.Command, Is.SameAs(mainViewModel.ShowModlistCommand));
        Assert.That(importButton?.Command, Is.SameAs(mainViewModel.ShowImportModsCommand));
    }

    [AvaloniaTest]
    public void ModlistPageAlwaysExposesModsFolderPicker()
    {
        var viewModel = new ModlistPageViewModel(new Settings());
        var view = new ModlistPageView { DataContext = viewModel };

        var button = view.FindControl<Button>("SelectModsLocationButton");
        var configButton = view.FindControl<Button>("SelectConfigLocationButton");

        Assert.That(button, Is.Not.Null);
        Assert.That(button!.Command, Is.SameAs(viewModel.SelectModsLocationCommand));
        Assert.That(configButton?.Command, Is.SameAs(viewModel.SelectConfigLocationCommand));
    }

    [AvaloniaTest]
    public void ImportPageExposesPackageSelectionAndDeployment()
    {
        var settings = new Settings();
        var modlistViewModel = new ModlistPageViewModel(settings);
        var viewModel = new ImportModsPageViewModel(settings, modlistViewModel, () => { });
        var view = new ImportModsPageView { DataContext = viewModel };

        var browseButton = view.FindControl<Button>("BrowseModZipsButton");
        var detectButton = view.FindControl<Button>("DetectAvailableModsButton");
        var detectionToggle = view.FindControl<ToggleSwitch>("ModDiscoveryToggle");
        var installButton = view.FindControl<Button>("InstallSelectedModsButton");

        Assert.That(browseButton?.Command, Is.SameAs(viewModel.BrowseZipFilesCommand));
        Assert.That(detectButton?.Command, Is.SameAs(viewModel.DetectAvailableModsCommand));
        Assert.That(detectionToggle, Is.Not.Null);
        Assert.That(viewModel.ModDiscoveryEnabled, Is.False);
        Assert.That(viewModel.DetectAvailableModsCommand.CanExecute(null), Is.False);
        Assert.That(installButton?.Command, Is.SameAs(viewModel.InstallSelectedCommand));
    }

    [AvaloniaTest]
    public async Task DetectionTogglePersistsConsentAndControlsScanning()
    {
        var settings = new Settings();
        var modlistViewModel = new ModlistPageViewModel(settings);
        var viewModel = new ImportModsPageViewModel(settings, modlistViewModel, () => { });

        await viewModel.DetectAvailableModsAsync();
        Assert.That(viewModel.Status, Does.Contain("detection is off"));

        viewModel.ModDiscoveryEnabled = true;
        Assert.Multiple(() =>
        {
            Assert.That(settings.ModDiscoveryEnabled, Is.True);
            Assert.That(settings.ModDiscoveryPromptShown, Is.True);
            Assert.That(viewModel.DetectAvailableModsCommand.CanExecute(null), Is.True);
        });

        viewModel.DetectedPackages.Add(new ModImportItem(new(
            "/tmp/example.zip", "example.zip", "tests.example", "Example", "Tests", "1.0.0")));
        viewModel.ModDiscoveryEnabled = false;

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.DetectedPackages, Is.Empty);
            Assert.That(viewModel.DetectAvailableModsCommand.CanExecute(null), Is.False);
            Assert.That(viewModel.DetectionEmptyText, Is.EqualTo("Local mod detection is off."));
        });
    }

    [AvaloniaTest]
    public void ModRowSeparatesSelectionFromEnabledState()
    {
        var model = new ModModel();
        var view = new ModlistCheckbox { DataContext = model };

        var selection = view.FindControl<CheckBox>("ModSelectionCheckBox");
        var enabled = view.FindControl<ToggleSwitch>("ModEnabledToggle");

        Assert.Multiple(() =>
        {
            Assert.That(selection, Is.Not.Null);
            Assert.That(enabled, Is.Not.Null);
            Assert.That(selection?.DataContext, Is.SameAs(model));
            Assert.That(enabled?.DataContext, Is.SameAs(model));
        });
    }
}
