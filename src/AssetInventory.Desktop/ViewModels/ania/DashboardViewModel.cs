namespace AssetInventory.Desktop.ViewModels;

public sealed class DashboardViewModel : ViewModelBase
{
    public DashboardViewModel(InventoryDashboardViewModel dashboard) => Dashboard = dashboard;

    public InventoryDashboardViewModel Dashboard { get; }
}