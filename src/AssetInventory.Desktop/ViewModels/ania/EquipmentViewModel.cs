namespace AssetInventory.Desktop.ViewModels;

public sealed class EquipmentViewModel : ViewModelBase
{
    public EquipmentViewModel(InventoryDashboardViewModel dashboard) => Dashboard = dashboard;

    public InventoryDashboardViewModel Dashboard { get; }
}