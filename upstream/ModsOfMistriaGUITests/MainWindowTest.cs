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
    public void Should_Type_Text_Into_TextBox()
    {
        var mainViewModel = new MainWindowViewModel(new Settings());

        // Setup controls:
        var window = new MainWindow() {DataContext = mainViewModel};

        // Open window:
        window.Show();

        Assert.AreEqual("MOMI GML Fork (Experimental)", window.Title);
    }

    [AvaloniaTest]
    public void ModlistPageAlwaysExposesModsFolderPicker()
    {
        var viewModel = new ModlistPageViewModel(new Settings());
        var view = new ModlistPageView { DataContext = viewModel };

        var button = view.FindControl<Button>("SelectModsLocationButton");

        Assert.That(button, Is.Not.Null);
        Assert.That(button!.Command, Is.SameAs(viewModel.SelectModsLocationCommand));
    }
}
