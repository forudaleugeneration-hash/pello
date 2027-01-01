using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.Input;

namespace AssetInventory.Desktop.ViewModels;

public sealed class StationeryStockRow : ViewModelBase
{
    private string _sku = string.Empty, _typeName = string.Empty, _itemName = string.Empty, _unit = "шт.", _warehouse = string.Empty;
    private int _quantity, _minStock;

    public string Sku { get => _sku; set => SetProperty(ref _sku, value); }
    public string TypeName { get => _typeName; set => SetProperty(ref _typeName, value); }
    public string ItemName { get => _itemName; set => SetProperty(ref _itemName, value); }
    public string Unit { get => _unit; set => SetProperty(ref _unit, value); }
    public int Quantity { get => _quantity; set { if (SetProperty(ref _quantity, value)) OnPropertyChanged(nameof(StockStatus)); } }
    public int MinStock { get => _minStock; set { if (SetProperty(ref _minStock, value)) OnPropertyChanged(nameof(StockStatus)); } }
    public string Warehouse { get => _warehouse; set => SetProperty(ref _warehouse, value); }
    public string StockStatus => Quantity <= MinStock ? "Критично" : "Норма";
}

public partial class InventoryDashboardViewModel
{
    private string _newPaperTypeName = string.Empty, _newPaperSku = string.Empty, _newPaperUnit = "шт.", _newPaperZone = "ЦС-1";
    private string _newPaperQuantity = "0", _newPaperMinQuantity = "0";
    private string _stationeryStatusMessage = "Учёт канцтоваров.";

    public ObservableCollection<StationeryStockRow> StationeryStocks { get; } = [];

    public string NewPaperTypeName { get => _newPaperTypeName; set => SetProperty(ref _newPaperTypeName, value); }
    public string NewPaperSku { get => _newPaperSku; set => SetProperty(ref _newPaperSku, value); }
    public string NewPaperUnit { get => _newPaperUnit; set => SetProperty(ref _newPaperUnit, value); }
    public string NewPaperZone { get => _newPaperZone; set => SetProperty(ref _newPaperZone, value); }
    public string NewPaperQuantity { get => _newPaperQuantity; set => SetProperty(ref _newPaperQuantity, value); }
    public string NewPaperMinQuantity { get => _newPaperMinQuantity; set => SetProperty(ref _newPaperMinQuantity, value); }
    public string StationeryStatusMessage { get => _stationeryStatusMessage; set => SetProperty(ref _stationeryStatusMessage, value); }

    public int StationeryCriticalCount => StationeryStocks.Count(s => s.Quantity <= s.MinStock);
    public int StationeryTotalUnits => StationeryStocks.Sum(s => s.Quantity);

    public IRelayCommand AddPaperTypeCommand { get; private set; } = null!;
    public IRelayCommand<StationeryStockRow> ReceiveOneStationeryCommand { get; private set; } = null!;
    public IRelayCommand<StationeryStockRow> ConsumeOneStationeryCommand { get; private set; } = null!;

    private void InitStationeryCommands()
    {
        AddPaperTypeCommand = new RelayCommand(AddPaperType);
        ReceiveOneStationeryCommand = new RelayCommand<StationeryStockRow>(row => AdjustStationery(row, 1));
        ConsumeOneStationeryCommand = new RelayCommand<StationeryStockRow>(row => AdjustStationery(row, -1));
    }

    private void NotifyStationeryMetrics()
    {
        OnPropertyChanged(nameof(StationeryCriticalCount));
        OnPropertyChanged(nameof(StationeryTotalUnits));
    }

    private void AddPaperType()
    {
        var name = NewPaperTypeName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name)) { StationeryStatusMessage = "Введите наименование."; return; }
        StationeryStocks.Add(new StationeryStockRow
        {
            Sku = string.IsNullOrWhiteSpace(NewPaperSku) ? $"PAP-{StationeryStocks.Count + 1:00}" : NewPaperSku.Trim(),
            TypeName = "Бумага",
            ItemName = name,
            Unit = string.IsNullOrWhiteSpace(NewPaperUnit) ? "шт." : NewPaperUnit.Trim(),
            Quantity = int.TryParse(NewPaperQuantity, out var q) ? Math.Max(0, q) : 0,
            MinStock = int.TryParse(NewPaperMinQuantity, out var m) ? Math.Max(0, m) : 0,
            Warehouse = NewPaperZone
        });
        NewPaperTypeName = string.Empty;
        NotifyStationeryMetrics();
    }

    private void AdjustStationery(StationeryStockRow? row, int delta)
    {
        if (row is null) return;
        row.Quantity = Math.Max(0, row.Quantity + delta);
        NotifyStationeryMetrics();
    }

    private IEnumerable<CriterionFieldItem> BuildStationeryCriteria(string code) => code switch
    {
        "PAP" => [CreateCombo("paperFormat", "Формат листа / рулона", true, false, "A4", "A3", "A5", "SRA3", "Рулон"), CreateSlider("density", "Плотность", 60, 300, 5, 80, "г/м²"), CreateCombo("whiteness", "Белизна / класс", true, false, "Класс C (146–150 CIE)", "Класс B (160–165 CIE)", "Класс A (168+ CIE)", "Цветная / пастель"), CreateCombo("packSize", "Фасовка", true, false, "Пачка 500 л.", "Пачка 250 л.", "Коробка 5×500 л.", "Рулон"), CreateFreeText("note", "Примечание (необязательно)")],
        "PEN" => [CreateCombo("penType", "Тип стержня", true, false, "Шариковая", "Гелевая", "Капиллярная", "Роллер"), CreateCombo("inkColor", "Цвет чернил", true, false, "Синий", "Чёрный", "Красный", "Зелёный", "Набор цветов"), CreateCombo("tipSize", "Толщина пишущего узла", true, false, "0.35 мм", "0.5 мм", "0.7 мм", "1.0 мм"), CreateCombo("gripType", "Корпус / грип", true, false, "Резиновый грип", "Пластик без грипа", "Автоматическая", "Масляные чернила"), CreateCombo("packSize", "Фасовка", true, false, "1 шт.", "Упаковка 12 шт.", "Упаковка 50 шт."), CreateFreeText("note", "Примечание (необязательно)")],
        "MUL" => [CreateCombo("paperFormat", "Формат", true, false, "A4", "A3", "A5"), CreateSlider("microns", "Толщина плёнки", 25, 120, 5, 45, "мкм"), CreateCombo("surfaceFinish", "Фактура", true, false, "Глянцевая", "Матовая", "Шагрень / апельсиновая корка"), CreateCombo("punching", "Перфорация", true, false, "Универсальная 11 отв.", "Усиленный край"), CreateCombo("packSize", "Фасовка", true, false, "50 шт.", "100 шт.", "200 шт."), CreateFreeText("note", "Примечание (необязательно)")],
        "CIP" => [CreateCombo("clipKind", "Вид изделия", true, false, "Скрепки металлические", "Скрепки виниловые", "Биндеры / зажимы"), CreateCombo("clipSize", "Размер", true, false, "28 мм", "33 мм", "50 мм", "19 мм", "25 мм", "32 мм", "41 мм", "51 мм"), CreateCombo("coating", "Покрытие", true, false, "Никелированные", "Оцинкованные", "ПВХ / цветные", "Воронёная сталь"), CreateCombo("packSize", "Фасовка", true, false, "100 шт.", "12 шт.", "24 шт.", "500 шт."), CreateFreeText("note", "Примечание (необязательно)")],
        _ => []
    };

    private static (string Display, string Tags) ComposeStationeryModel(string code, Func<string, string> get, Func<IEnumerable<string>, string> wrapTags)
    {
        var (prefix, parts, tags) = code switch
        {
            "PAP" => ("Бумага", new[] { get("paperFormat"), get("density"), get("whiteness"), get("packSize"), get("note") }, new[] { get("paperFormat"), get("density"), get("whiteness"), get("packSize"), get("note") }),
            "PEN" => ("Ручка", new[] { get("penType"), get("inkColor"), get("tipSize"), get("gripType"), get("packSize"), get("note") }, new[] { get("penType"), get("inkColor"), get("tipSize"), get("gripType"), get("packSize"), get("note") }),
            "MUL" => ("Мультифора", new[] { get("paperFormat"), get("microns"), get("surfaceFinish"), get("punching"), get("packSize"), get("note") }, new[] { get("paperFormat"), get("microns"), get("surfaceFinish"), get("punching"), get("packSize"), get("note") }),
            "CIP" => (string.Empty, new[] { get("clipKind"), get("clipSize"), get("coating"), get("packSize"), get("note") }, new[] { get("clipKind"), get("clipSize"), get("coating"), get("packSize"), get("note") }),
            _ => (string.Empty, Array.Empty<string>(), Array.Empty<string>())
        };
        var first = string.IsNullOrEmpty(prefix) ? parts.FirstOrDefault() : $"{prefix} {parts.FirstOrDefault()}".Trim();
        var display = string.Join(", ", new[] { first }.Concat(parts.Skip(1)).Where(s => !string.IsNullOrEmpty(s)));
        return (display, wrapTags(tags));
    }
}