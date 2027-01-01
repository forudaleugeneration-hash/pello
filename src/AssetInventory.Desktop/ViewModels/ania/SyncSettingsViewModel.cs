namespace AssetInventory.Desktop.ViewModels;

public sealed class SyncSettingsViewModel : ViewModelBase
{
    public SyncSettingsViewModel(InventoryDashboardViewModel dashboard) => Dashboard = dashboard;

    public InventoryDashboardViewModel Dashboard { get; }
}