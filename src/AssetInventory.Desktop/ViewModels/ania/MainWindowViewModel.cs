using CommunityToolkit.Mvvm.Input;

namespace AssetInventory.Desktop.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    private string _brandTitle = "Allaranto";
    private string _environmentBadge = "Учёт оргтехники и канцелярии · Автономно";
    private string _sectionTitle = "Обзор завода";
    private string _headerQueueBadge = "Критично: 0";
    private string _headerDbState = "Техники: 0";
    private ViewModelBase _currentView;

    public MainWindowViewModel()
    {
        Dashboard = new InventoryDashboardViewModel();
        EquipmentVm = new EquipmentViewModel(Dashboard);
        StationeryVm = new StationeryViewModel(Dashboard);
        TemplatesVm = new DocumentsViewModel(Dashboard);
        SyncVm = new SyncSettingsViewModel(Dashboard);

        _currentView = Dashboard;

        ShowDashboardCommand = new RelayCommand(ShowDashboard);
        ShowEquipmentCommand = new RelayCommand(() => SetSection("Оргтехника завода", EquipmentVm));
        ShowStationeryCommand = new RelayCommand(() => SetSection("Наличие канцелярии на заводе", StationeryVm));
        ShowDocumentsCommand = new RelayCommand(() => SetSection("Акты и ревизия", TemplatesVm));
        ShowTemplatesCommand = new RelayCommand(() => SetSection("Типы и шаблоны", TemplatesVm));
        ShowSyncCommand = new RelayCommand(() => SetSection("Связь с Allaranto", SyncVm));

        SyncHeaderFromDashboard();
    }

    public InventoryDashboardViewModel Dashboard { get; }
    public EquipmentViewModel EquipmentVm { get; }
    public StationeryViewModel StationeryVm { get; }
    public DocumentsViewModel TemplatesVm { get; }
    public SyncSettingsViewModel SyncVm { get; }

    public string BrandTitle { get => _brandTitle; set => SetProperty(ref _brandTitle, value); }
    public string EnvironmentBadge { get => _environmentBadge; set => SetProperty(ref _environmentBadge, value); }
    public string SectionTitle { get => _sectionTitle; set => SetProperty(ref _sectionTitle, value); }
    public string HeaderQueueBadge { get => _headerQueueBadge; set => SetProperty(ref _headerQueueBadge, value); }
    public string HeaderDbState { get => _headerDbState; set => SetProperty(ref _headerDbState, value); }

    public ViewModelBase CurrentView
    {
        get => _currentView;
        set => SetProperty(ref _currentView, value);
    }

    public IRelayCommand ShowDashboardCommand { get; }
    public IRelayCommand ShowEquipmentCommand { get; }
    public IRelayCommand ShowStationeryCommand { get; }
    public IRelayCommand ShowDocumentsCommand { get; }
    public IRelayCommand ShowTemplatesCommand { get; }
    public IRelayCommand ShowSyncCommand { get; }

    public void ShowDashboard() => SetSection("Обзор завода", Dashboard);

    public void SyncHeaderFromDashboard()
    {
        HeaderQueueBadge = $"Критично: {Dashboard.StationeryCriticalCount}";
        HeaderDbState = $"Техники: {Dashboard.EquipmentTotal} (в ремонте: {Dashboard.EquipmentRepairTotal})";
    }

    private void SetSection(string title, ViewModelBase viewModel)
    {
        SectionTitle = title;
        CurrentView = viewModel;
        SyncHeaderFromDashboard();
    }
}