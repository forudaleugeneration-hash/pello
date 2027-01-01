using Avalonia.Controls;
using Avalonia.Interactivity;
using AssetInventory.Desktop.ViewModels;

namespace AssetInventory.Desktop.Views;

public partial class StationeryView : UserControl
{
    public StationeryView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InventoryDashboardViewModel dashboard)
            DataContext = new StationeryViewModel(dashboard);
        else if (DataContext is MainWindowViewModel mainVm)
            DataContext = mainVm.StationeryVm;
        else
            DataContext ??= new StationeryViewModel(new InventoryDashboardViewModel());
    }
}