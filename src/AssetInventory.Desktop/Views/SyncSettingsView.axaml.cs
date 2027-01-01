using Avalonia.Controls;
using Avalonia.Interactivity;
using AssetInventory.Desktop.ViewModels;

namespace AssetInventory.Desktop.Views;

public partial class SyncSettingsView : UserControl
{
    public SyncSettingsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InventoryDashboardViewModel dashboard)
            DataContext = new SyncSettingsViewModel(dashboard);
        else if (DataContext is MainWindowViewModel mainVm)
            DataContext = mainVm.SyncVm;
        else
            DataContext ??= new SyncSettingsViewModel(new InventoryDashboardViewModel());
    }
}