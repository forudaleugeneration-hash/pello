using AssetInventory.Desktop.ViewModels;

namespace AssetInventory.Desktop.ViewModels;

public sealed class StationeryViewModel : ViewModelBase
{
    public StationeryViewModel(InventoryDashboardViewModel dashboard) => Dashboard = dashboard;

    public InventoryDashboardViewModel Dashboard { get; }
}