using Avalonia;
using Avalonia.Headless.NUnit;
using Garethp.ModsOfMistriaGUI;
using Garethp.ModsOfMistriaGUI.ViewModels;
using Garethp.ModsOfMistriaGUI.Views;
using Garethp.ModsOfMistriaGUI.Models;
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
        var deployButton = view.FindControl<Button>("DeploySelectedModsButton");

        Assert.That(browseButton?.Command, Is.SameAs(viewModel.BrowseZipFilesCommand));
        Assert.That(deployButton?.Command, Is.SameAs(viewModel.DeploySelectedCommand));
    }
}
