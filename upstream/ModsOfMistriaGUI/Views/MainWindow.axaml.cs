using Avalonia.Controls;
using Garethp.ModsOfMistriaGUI.ViewModels;

namespace Garethp.ModsOfMistriaGUI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Opened += OnOpened;
    }

    private async void OnOpened(object? sender, EventArgs args)
    {
        if (DataContext is MainWindowViewModel viewModel)
            await viewModel.OfferModDiscoveryConsentAsync();
    }
}
