using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;

namespace AssetInventory.Desktop.ViewModels;

public sealed class DocumentsViewModel : ViewModelBase
{
    private string _newDocTitle = string.Empty;
    private string _newDocScope = "Цех №1 → Склад №1";

    public DocumentsViewModel(InventoryDashboardViewModel dashboard)
    {
        Dashboard = dashboard;
        Documents =
        [
            "АКТ-001 · Выдача · INV-PRN-0101 · Соколов А.В. (Корпус А, 204)",
            "АКТ-002 · Ремонт · INV-PRN-0102 · Сервисный салон",
            "АКТ-003 · Приход · K-PPR-A4-80 · 40 пачек (Склад №1)"
        ];
        CreateDocumentCommand = new RelayCommand(CreateDocument);
    }

    public InventoryDashboardViewModel Dashboard { get; }

    public ObservableCollection<string> Documents { get; }

    public string NewDocTitle
    {
        get => _newDocTitle;
        set => SetProperty(ref _newDocTitle, value);
    }

    public string NewDocScope
    {
        get => _newDocScope;
        set => SetProperty(ref _newDocScope, value);
    }

    public IRelayCommand CreateDocumentCommand { get; }

    private void CreateDocument()
    {
        if (string.IsNullOrWhiteSpace(NewDocTitle))
            return;

        Documents.Insert(0, $"АКТ-{Documents.Count + 1:000} · {NewDocScope} · {NewDocTitle.Trim()}");
        NewDocTitle = string.Empty;
    }
}