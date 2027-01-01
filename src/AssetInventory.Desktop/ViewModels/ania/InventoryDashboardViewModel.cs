using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using AssetInventory.Desktop.Models;
using Avalonia;
using Avalonia.Media;
using CommunityToolkit.Mvvm.Input;

namespace AssetInventory.Desktop.ViewModels;

public enum CriterionInputKind { Combo, Slider, FreeText, Spacer }

public sealed record DropdownOptionItem(string Value, bool IsHeader)
{
    public bool IsSelectable => !IsHeader;
    public string DisplayText => IsHeader ? Value.Trim('-', ' ').ToUpperInvariant() : Value;
    public FontWeight FontWeight => IsHeader ? FontWeight.Bold : FontWeight.Normal;
    public double FontSize => IsHeader ? 11 : 13;
    public IBrush Foreground => IsHeader ? new SolidColorBrush(Color.Parse("#4A5B73")) : new SolidColorBrush(Color.Parse("#141C2B"));
    public Thickness Margin => IsHeader ? new Thickness(0, 5, 0, 2) : new Thickness(2, 1);
}

public sealed class ComponentUnitItem : ViewModelBase
{
    private string _assignedPcInventory = string.Empty;
    private bool _isWrittenOff;
    private bool _isUsed;
    private bool _isSelected;
    private double _holdProgress;
    private IBrush? _holdGradientBrush;

    public string InventoryNumber { get; init; } = string.Empty;
    public string ComponentCode { get; init; } = string.Empty;
    public int ModelOrderNumber { get; init; }
    public int UnitSequenceNumber { get; init; }
    public string ModelTitle { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, string> Criteria { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public bool IsOperatingSystem => string.Equals(ComponentCode, "OS", StringComparison.OrdinalIgnoreCase);

    public bool IsWrittenOff
    {
        get => _isWrittenOff;
        set
        {
            if (!SetProperty(ref _isWrittenOff, value)) return;
            OnPropertyChanged(nameof(IsFree));
            OnPropertyChanged(nameof(LocationDisplay));
            OnPropertyChanged(nameof(LocationColumnDisplay));
            OnPropertyChanged(nameof(StatusColumnDisplay));
            OnPropertyChanged(nameof(StatusColor));
        }
    }

    public bool IsUsed
    {
        get => _isUsed;
        set
        {
            if (!SetProperty(ref _isUsed, value)) return;
            OnPropertyChanged(nameof(LocationDisplay));
            OnPropertyChanged(nameof(StatusColumnDisplay));
            OnPropertyChanged(nameof(StatusColor));
        }
    }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (!SetProperty(ref _isSelected, value)) return;
            if (!value)
            {
                HoldProgress = 0;
                HoldGradientBrush = null;
            }
            OnPropertyChanged(nameof(RowBackground));
            OnPropertyChanged(nameof(RowBorderBrush));
        }
    }

    public double HoldProgress
    {
        get => _holdProgress;
        set => SetProperty(ref _holdProgress, Math.Clamp(value, 0, 1));
    }

    public IBrush? HoldGradientBrush
    {
        get => _holdGradientBrush;
        set => SetProperty(ref _holdGradientBrush, value);
    }

    public string AssignedPcInventory
    {
        get => _assignedPcInventory;
        set
        {
            if (!SetProperty(ref _assignedPcInventory, value ?? string.Empty)) return;
            OnPropertyChanged(nameof(IsFree));
            OnPropertyChanged(nameof(LocationDisplay));
            OnPropertyChanged(nameof(LocationColumnDisplay));
            OnPropertyChanged(nameof(StatusColumnDisplay));
            OnPropertyChanged(nameof(StatusColor));
        }
    }

    public bool IsFree => !IsWrittenOff && string.IsNullOrWhiteSpace(_assignedPcInventory);

    public string LocationColumnDisplay => IsWrittenOff
        ? "Архив списания"
        : (string.IsNullOrWhiteSpace(_assignedPcInventory) ? "Склад" : $"ПК {_assignedPcInventory}");

    public string StatusColumnDisplay => IsWrittenOff
        ? (IsOperatingSystem ? "Списана" : "Списано")
        : (!string.IsNullOrWhiteSpace(_assignedPcInventory)
            ? $"Установлено ({_assignedPcInventory})"
            : (IsUsed ? "Свободно (Б/У)" : "Свободно (новое)"));

    public string LocationDisplay => IsWrittenOff
        ? (IsOperatingSystem ? "Списано (ОС)" : "Списано")
        : (string.IsNullOrWhiteSpace(_assignedPcInventory)
            ? (IsUsed ? "Склад (Б/У)" : "Склад (свободно)")
            : _assignedPcInventory);

    public IBrush StatusColor => IsWrittenOff
        ? new SolidColorBrush(Color.Parse("#B91C1C"))
        : (IsFree
            ? (IsUsed ? new SolidColorBrush(Color.Parse("#B45309")) : new SolidColorBrush(Color.Parse("#15803D")))
            : new SolidColorBrush(Color.Parse("#475569")));

    public IBrush RowBackground => IsSelected
        ? new SolidColorBrush(Color.Parse("#EEF4FF"))
        : new SolidColorBrush(Color.Parse("#FFFFFF"));

    public IBrush RowBorderBrush => IsSelected
        ? new SolidColorBrush(Color.Parse("#3B82F6"))
        : new SolidColorBrush(Color.Parse("#E2E8F0"));
}

public sealed class ModelEntryItem : ViewModelBase
{
    private int _nextUnitSequence = 1;

    public string ComponentCode { get; init; } = string.Empty;
    public int ComponentTypeNumber { get; init; }
    public int ModelOrderNumber { get; init; }
    public string ModelName { get; init; } = string.Empty;
    public int ReleaseYear { get; init; }
    public string HiddenTags { get; init; } = string.Empty;
    public ObservableCollection<CriterionFieldItem> Criteria { get; } = [];
    public Dictionary<string, Dictionary<string, int>> QuantifiedSpecs { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ObservableCollection<ComponentUnitItem> PhysicalUnits { get; } = [];

    public bool IsComponentModel => ComponentTypeNumber > 0;
    public bool IsOperatingSystem => string.Equals(ComponentCode, "OS", StringComparison.OrdinalIgnoreCase);
    public string Title => $"{ModelName} ({ReleaseYear})";
    public string SortAndFilterKey => $"{ModelName} {HiddenTags}".Trim();
    public int FreeUnitsCount => PhysicalUnits.Count(u => u.IsFree);
    public int WrittenOffUnitsCount => PhysicalUnits.Count(u => u.IsWrittenOff);
    public string UnitsSummary => IsOperatingSystem
        ? $"Всего лицензий: {PhysicalUnits.Count} · Свободно: {FreeUnitsCount} · Списано: {WrittenOffUnitsCount}"
        : $"Всего: {PhysicalUnits.Count} · Свободно: {FreeUnitsCount}";

    public ComponentUnitItem AddPhysicalUnit(bool immediateWriteOffForOs = false)
    {
        var seq = _nextUnitSequence++;
        var inv = $"{ComponentTypeNumber:00}-{ModelOrderNumber:00000}-{seq:00000000}";
        var critMap = Criteria
            .Where(c => !c.IsSpacer)
            .ToDictionary(c => c.Key, c => c.Value ?? string.Empty, StringComparer.OrdinalIgnoreCase);

        var unit = new ComponentUnitItem
        {
            InventoryNumber = inv,
            ComponentCode = ComponentCode,
            ModelOrderNumber = modelOrderNumberOrDefault(ModelOrderNumber),
            UnitSequenceNumber = seq,
            ModelTitle = Title,
            Criteria = critMap
        };

        if (IsOperatingSystem && immediateWriteOffForOs)
        {
            unit.IsWrittenOff = true;
            unit.AssignedPcInventory = "СПИСАНО (ОС)";
        }

        PhysicalUnits.Add(unit);
        RefreshUnitStats();
        return unit;
    }

    private static int modelOrderNumberOrDefault(int value) => value > 0 ? value : 1;

    public void RefreshUnitStats()
    {
        OnPropertyChanged(nameof(FreeUnitsCount));
        OnPropertyChanged(nameof(WrittenOffUnitsCount));
        OnPropertyChanged(nameof(UnitsSummary));
    }

    public IReadOnlyDictionary<string, int> GetSpecQuantities(string key)
    {
        if (QuantifiedSpecs.TryGetValue(key, out var map))
            return map;

        var field = Criteria.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase));
        if (field is null)
            return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        return field.GetQuantifiedMap();
    }

    public int GetSpecQuantity(string key, string itemName) =>
        GetSpecQuantities(key).GetCount(itemName);
}

public sealed class TemplateVariantItem : ViewModelBase
{
    private string _name = string.Empty, _size = string.Empty, _packSpec = string.Empty, _unit = "шт.", _notes = string.Empty;
    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public string Size { get => _size; set => SetProperty(ref _size, value); }
    public string PackSpec { get => _packSpec; set => SetProperty(ref _packSpec, value); }
    public string Unit { get => _unit; set => SetProperty(ref _unit, value); }
    public string Notes { get => _notes; set => SetProperty(ref _notes, value); }
}

public sealed class TypeTemplateRow : ViewModelBase
{
    private TemplateVariantItem? _selectedVariant;
    private bool _isExpanded;
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Unit { get; init; } = "шт.";
    public int InventoryDigit { get; init; }
    public int ComponentTypeNumber { get; init; }
    public string Notes { get; init; } = string.Empty;
    public ObservableCollection<string> Models { get; } = [];
    public ObservableCollection<ModelEntryItem> ModelEntries { get; } = [];
    public ObservableCollection<TemplateVariantItem> Variants { get; } = [];
    public bool IsExpanded { get => _isExpanded; set => SetProperty(ref _isExpanded, value); }
    public TemplateVariantItem? SelectedVariant { get => _selectedVariant; set => SetProperty(ref _selectedVariant, value); }
}

public sealed class TemplateCategoryGroup : ViewModelBase
{
    private bool _isExpanded = true;
    public string CategoryName { get; init; } = string.Empty;
    public ObservableCollection<string> Criteria { get; } = [];
    public ObservableCollection<TypeTemplateRow> Templates { get; } = [];
    public string SummaryLine => $"Подкатегорий: {Templates.Count} · Критериев: {Criteria.Count}";
    public bool IsExpanded { get => _isExpanded; set => SetProperty(ref _isExpanded, value); }
    public void RefreshSummary() => OnPropertyChanged(nameof(SummaryLine));
}

public partial class InventoryDashboardViewModel : ViewModelBase
{
    private bool _isSuppressingCriteriaCompose;
    private string _newTypeCode = string.Empty, _newTypeName = string.Empty, _newTypeCategory = "Оргтехника", _newTypeUnit = "шт.", _newTypeNotes = string.Empty;
    private string _statusMessage = "3 категории: Оргтехника, Комплектующее, Канцтовары.";
    private string _newModelCategory = "Оргтехника", _newModelName = string.Empty, _newModelYear = "2025";
    private string _modelStatusMessage = "Выберите категорию и подкатегорию.";
    private TypeTemplateRow? _selectedSubcategoryForModel;
    private ComponentUnitItem? _selectedComponentUnit;

    public InventoryDashboardViewModel(Func<DbCatalogSnapshot>? dbLoader = null)
    {
        AddTypeCommand = new RelayCommand(AddTypeTemplate);
        AddModelToSubcategoryCommand = new RelayCommand(AddModelToSubcategory);
        AddComponentUnitToModelCommand = new RelayCommand<ModelEntryItem>(AddComponentUnitToModel);
        WriteOffComponentUnitCommand = new RelayCommand<ComponentUnitItem>(WriteOffComponentUnit);
        ReturnComponentUnitToWarehouseCommand = new RelayCommand<ComponentUnitItem>(ReturnComponentUnitToWarehouse);
        SelectComponentUnitCommand = new RelayCommand<ComponentUnitItem>(SelectComponentUnit);
        ResetCriteriaCommand = new RelayCommand(ResetCriteria);
        ExpandAllTemplatesCommand = new RelayCommand(() => SetAllTemplatesExpanded(true));
        CollapseAllTemplatesCommand = new RelayCommand(() => SetAllTemplatesExpanded(false));

        InitEquipmentCommands();
        InitStationeryCommands();

        DbCatalogSnapshot? snapshot = null;
        try { snapshot = dbLoader?.Invoke(); } catch { snapshot = null; }
        LoadSnapshot(snapshot ?? CreateFallbackSnapshot());
    }

    public ObservableCollection<string> CategoryOptions { get; } = ["Оргтехника", "Комплектующее", "Канцтовары"];
    public ObservableCollection<TemplateCategoryGroup> TemplateGroups { get; } = [];
    public ObservableCollection<TypeTemplateRow> AvailableSubcategoriesForModel { get; } = [];
    public ObservableCollection<CriterionFieldItem> CriteriaFields { get; } = [];
    public ObservableCollection<CriterionFieldItem> StandardCriteriaFields { get; } = [];
    public ObservableCollection<CriterionFieldItem> ShopLinkCriteriaFields { get; } = [];
    public ObservableCollection<LocationRecord> Locations { get; } = [];
    public ObservableCollection<EmployeeRecord> Employees { get; } = [];

    public bool HasShopLinkCriteria => ShopLinkCriteriaFields.Count > 0;
    public string NewTypeCode { get => _newTypeCode; set => SetProperty(ref _newTypeCode, value); }
    public string NewTypeName { get => _newTypeName; set => SetProperty(ref _newTypeName, value); }
    public string NewTypeCategory { get => _newTypeCategory; set => SetProperty(ref _newTypeCategory, value); }
    public string NewTypeUnit { get => _newTypeUnit; set => SetProperty(ref _newTypeUnit, value); }
    public string NewTypeNotes { get => _newTypeNotes; set => SetProperty(ref _newTypeNotes, value); }
    public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }

    public ComponentUnitItem? SelectedComponentUnit
    {
        get => _selectedComponentUnit;
        set
        {
            if (ReferenceEquals(_selectedComponentUnit, value)) return;
            if (_selectedComponentUnit is not null) _selectedComponentUnit.IsSelected = false;
            SetProperty(ref _selectedComponentUnit, value);
            if (_selectedComponentUnit is not null) _selectedComponentUnit.IsSelected = true;
        }
    }

    public string NewModelCategory
    {
        get => _newModelCategory;
        set { if (!SetProperty(ref _newModelCategory, value)) return; RefreshSubcategoriesForModel(); RebuildCriteriaFields(); }
    }

    public TypeTemplateRow? SelectedSubcategoryForModel
    {
        get => _selectedSubcategoryForModel;
        set { if (!SetProperty(ref _selectedSubcategoryForModel, value)) return; OnPropertyChanged(nameof(IsModelNameManual)); RebuildCriteriaFields(); }
    }

    public bool IsModelNameManual => SelectedSubcategoryForModel?.Code is not (
        "MOT" or "GPU" or "CPU" or "RAM" or "STO" or "PSU" or "MON" or "OS" or
        "PRN-LAS" or "MFP" or "SCN" or "PLT" or "MOU" or "KEY" or "CAC" or
        "PAP" or "PEN" or "MUL" or "CIP");

    public string NewModelName { get => _newModelName; set => SetProperty(ref _newModelName, value); }
    public string NewModelYear { get => _newModelYear; set => SetProperty(ref _newModelYear, value); }
    public string ModelStatusMessage { get => _modelStatusMessage; set => SetProperty(ref _modelStatusMessage, value); }

    public int TemplatesTotal => TemplateGroups.Sum(g => g.Templates.Count);

    public IRelayCommand AddTypeCommand { get; }
    public IRelayCommand AddModelToSubcategoryCommand { get; }
    public IRelayCommand<ModelEntryItem> AddComponentUnitToModelCommand { get; }
    public IRelayCommand<ComponentUnitItem> WriteOffComponentUnitCommand { get; }
    public IRelayCommand<ComponentUnitItem> ReturnComponentUnitToWarehouseCommand { get; }
    public IRelayCommand<ComponentUnitItem> SelectComponentUnitCommand { get; }
    public IRelayCommand ResetCriteriaCommand { get; }
    public IRelayCommand ExpandAllTemplatesCommand { get; }
    public IRelayCommand CollapseAllTemplatesCommand { get; }

    public static int GetComponentTypeNumber(string code) => code switch
    {
        "MOT" => 1,
        "CPU" => 2,
        "GPU" => 3,
        "RAM" => 4,
        "STO" => 5,
        "PSU" => 6,
        "MON" => 7,
        "OS" => 8,
        "MOU" => 9,
        "KEY" => 10,
        _ => 0
    };

    private static DbCatalogSnapshot CreateFallbackSnapshot() => new()
    {
        Locations = [new LocationRecord(1, "ПТО", "Корпус №1", "Каб. 201"), new LocationRecord(2, "КБ", "Корпус №1", "Каб. 202")],
        Employees =
        [
            new EmployeeRecord(1, "orlov.av", "Орлов А.В.", "ПТО", "Корпус №1", "Каб. 201", "6-0001", "5-0001", "8-0001", "7-0001"),
            new EmployeeRecord(2, "smirnova.ep", "Смирнова Е.П.", "ПТО", "Корпус №1", "Каб. 201", "6-0002", "5-0002", "8-0002", "7-0002"),
            new EmployeeRecord(3, "kim.ds", "Ким Д.С.", "КБ", "Корпус №1", "Каб. 202", "6-0003", "5-0003", "8-0003", "7-0003"),
            new EmployeeRecord(4, "morozova.tg", "Морозова Т.Г.", "КБ", "Корпус №1", "Каб. 202", "6-0004", "5-0004", "8-0004", "7-0004")
        ],
        Motherboards = [new MotherboardSpec(1, "ASUS PRIME B660M-K", "Intel", "LGA1700", "B660", "AMI", "DDR4")],
        Processors = [new ProcessorSpec(1, "Intel Core i5-12400", "Intel", "LGA1700", "6/12", "2.5-4.4 ГГц", "B660,H610,Z690")],
        MemoryModules = [new MemoryModuleSpec(1, "Kingston Fury 16GB", "16 ГБ", "DDR4", "3200 МГц")],
        PowerSupplies = [new PowerSupplySpec(1, "FSP Hydro 500W", "500 Вт", "80+ Bronze")]
    };

    private void LoadSnapshot(DbCatalogSnapshot s)
    {
        Locations.Clear(); foreach (var x in s.Locations) Locations.Add(x);
        Employees.Clear(); foreach (var x in s.Employees) Employees.Add(x);

        LoadComponentSnapshot(s);
        BuildCategoriesFromSnapshot(s);
        RefreshPcAssemblyCatalogFromDocuments();
        RefreshAllComponentUnitPickers();

        SelectedLocation = Locations.FirstOrDefault();
        SelectedEmployee = Employees.FirstOrDefault();
        SelectedTicketEmployee = Employees.FirstOrDefault();
        SelectedEquipmentGroup = EquipmentGroups.FirstOrDefault();

        RefreshSubcategoriesForModel();
        RebuildCriteriaFields();
        RefreshTicketInventories();
        NotifyMetrics();
    }

    private void BuildCategoriesFromSnapshot(DbCatalogSnapshot s)
    {
        TemplateGroups.Clear();
        EquipmentGroups.Clear();

        var org = new TemplateCategoryGroup { CategoryName = "Оргтехника", IsExpanded = true };
        org.Criteria.Add("Привязана к кабинету (принтер/МФУ/сканер/плоттер)");
        org.Criteria.Add("Привязана к сотруднику (ПК/монитор)");

        var orgSpecs = new (string Code, string Name, int Digit, string Notes, IEnumerable<string> Models)[]
        {
            ("PRN-LAS", "Принтеры", 1, "Кабинетная техника", s.TemplateModels.Where(m => m.TemplateCode == "PRN-LAS").Select(m => m.ModelName)),
            ("MFP", "МФУ", 2, "Кабинетная техника", s.TemplateModels.Where(m => m.TemplateCode == "MFP").Select(m => m.ModelName)),
            ("SCN", "Сканеры", 3, "Кабинетная техника", s.TemplateModels.Where(m => m.TemplateCode == "SCN").Select(m => m.ModelName)),
            ("PLT", "Плоттеры", 4, "Кабинетная техника", s.TemplateModels.Where(m => m.TemplateCode == "PLT").Select(m => m.ModelName)),
            ("PC", "Компьютеры", 6, "Сборка из комплектующих", []),
            ("CAC", "Калькуляторы", 9, "Офисная техника", [])
        };

        foreach (var item in orgSpecs)
        {
            var row = new TypeTemplateRow { Code = item.Code, Name = item.Name, Category = "Оргтехника", InventoryDigit = item.Digit, Notes = item.Notes };
            foreach (var m in item.Models) { row.Models.Add(m); row.ModelEntries.Add(new ModelEntryItem { ModelName = m, ReleaseYear = 2024 }); }
            org.Templates.Add(row);

            var eqGroup = new EquipmentGroupRow { Code = item.Code, InventoryDigit = item.Digit, TypeName = item.Name, IsExpanded = item.Code is "PRN-LAS" or "PC" };
            foreach (var m in row.Models) eqGroup.Models.Add(m);
            EquipmentGroups.Add(eqGroup);
        }

        var comp = new TemplateCategoryGroup { CategoryName = "Комплектующее", IsExpanded = true };
        comp.Criteria.Add("Независимые критерии без взаимных блокировок и каскадного сброса");
        foreach (var (code, name, digit) in new[] { ("MOT", "Материнские платы", 0), ("CPU", "Процессоры", 0), ("GPU", "Видеокарты", 0), ("RAM", "Оперативная память", 0), ("STO", "Накопители", 0), ("PSU", "Блок питания", 0), ("MON", "Мониторы", 5), ("OS", "ОС", 0) })
            comp.Templates.Add(new TypeTemplateRow { Code = code, Name = name, Category = "Комплектующее", InventoryDigit = digit, ComponentTypeNumber = GetComponentTypeNumber(code) });

        AddPeripheralTemplateAndGroup(comp, "MOU", "Мыши", 7, s.Mice.Select(x => x.DisplayName));
        AddPeripheralTemplateAndGroup(comp, "KEY", "Клавиатура", 8, s.Keyboards.Select(x => x.DisplayName));

        var monEqGroup = new EquipmentGroupRow { Code = "MON", InventoryDigit = 5, TypeName = "Мониторы", IsExpanded = false };
        foreach (var m in s.Monitors.Select(x => x.DisplayName)) monEqGroup.Models.Add(m);
        EquipmentGroups.Add(monEqGroup);

        var stat = new TemplateCategoryGroup { CategoryName = "Канцтовары", IsExpanded = true };
        stat.Criteria.Add("Формат, плотность, фасовка и расходные характеристики");
        stat.Criteria.Add("Учёт остатков и минимального порога на складе");
        stat.Templates.Add(new TypeTemplateRow { Code = "PAP", Name = "Бумага", Category = "Канцтовары", Unit = "пачка", Notes = "Формат, плотность, белизна, фасовка" });
        stat.Templates.Add(new TypeTemplateRow { Code = "PEN", Name = "Ручки", Category = "Канцтовары", Unit = "шт.", Notes = "Тип, цвет, узел, фасовка" });
        stat.Templates.Add(new TypeTemplateRow { Code = "MUL", Name = "Мультифоры", Category = "Канцтовары", Unit = "уп.", Notes = "Формат, мкм, фактура, фасовка" });
        stat.Templates.Add(new TypeTemplateRow { Code = "CIP", Name = "Скрепки", Category = "Канцтовары", Unit = "уп.", Notes = "Вид, размер, покрытие, фасовка" });

        TemplateGroups.Add(org);
        TemplateGroups.Add(comp);
        TemplateGroups.Add(stat);
    }

    private void AddPeripheralTemplateAndGroup(TemplateCategoryGroup comp, string code, string name, int digit, IEnumerable<string> models)
    {
        var typeNum = GetComponentTypeNumber(code);
        var row = new TypeTemplateRow { Code = code, Name = name, Category = "Комплектующее", InventoryDigit = digit, ComponentTypeNumber = typeNum, Notes = "Личная периферия" };
        var order = 1;
        foreach (var m in models)
        {
            row.Models.Add(m);
            row.ModelEntries.Add(new ModelEntryItem { ComponentCode = code, ComponentTypeNumber = typeNum, ModelOrderNumber = order++, ModelName = m, ReleaseYear = 2024 });
        }
        comp.Templates.Add(row);

        var eqGroup = new EquipmentGroupRow { Code = code, InventoryDigit = digit, TypeName = name, IsExpanded = false };
        foreach (var m in row.Models) eqGroup.Models.Add(m);
        EquipmentGroups.Add(eqGroup);
    }

    private void RefreshSubcategoriesForModel()
    {
        AvailableSubcategoriesForModel.Clear();
        var group = TemplateGroups.FirstOrDefault(g => g.CategoryName == NewModelCategory);
        if (group is null) return;
        foreach (var t in group.Templates) AvailableSubcategoriesForModel.Add(t);
        SelectedSubcategoryForModel = AvailableSubcategoriesForModel.FirstOrDefault();
    }

    private void SyncCriteriaSections()
    {
        StandardCriteriaFields.Clear();
        ShopLinkCriteriaFields.Clear();
        foreach (var field in CriteriaFields)
        {
            if (field.IsSpacer) continue;
            if (field.IsShopLinkField) ShopLinkCriteriaFields.Add(field);
            else StandardCriteriaFields.Add(field);
        }
        OnPropertyChanged(nameof(HasShopLinkCriteria));
    }

    private CriterionFieldItem CreateCombo(string key, string label, bool allowDashDefault, bool allowMulti, params string[] options)
        => CreateCombo(key, label, allowDashDefault, allowMulti, supportsCounts: false, options);

    private CriterionFieldItem CreateCombo(string key, string label, bool allowDashDefault, bool allowMulti, bool supportsCounts, params string[] options)
    {
        var item = new CriterionFieldItem(OnCriterionChanged)
        {
            Key = key,
            Label = label,
            InputKind = CriterionInputKind.Combo,
            AllowMultipleSelection = allowMulti,
            SupportsItemCounts = allowMulti && supportsCounts,
            IsEnabled = true
        };
        if (allowDashDefault && !options.Contains("—")) item.Options.Add("—");
        foreach (var o in options) if (!string.IsNullOrEmpty(o) && !item.Options.Contains(o)) item.Options.Add(o);
        item.RebuildOptionEntries();
        item.SetValueDirect(allowDashDefault ? "—" : (options.FirstOrDefault(o => o != "—" && !CriterionFieldItem.IsHeaderOption(o)) ?? "—"));
        if (allowMulti) item.RebuildChipsetItemsFromOptions();
        return item;
    }

    private CriterionFieldItem CreateFreeText(string key, string label, string initial = "") =>
        new(OnCriterionChanged) { Key = key, Label = label, InputKind = CriterionInputKind.FreeText, Value = initial, IsEnabled = true };

    private CriterionFieldItem CreateSlider(string key, string label, double min, double max, double tick, double initial, string unit, bool isDecimal = false)
    {
        var item = new CriterionFieldItem(OnCriterionChanged)
        {
            Key = key,
            Label = label,
            InputKind = CriterionInputKind.Slider,
            MinValue = min,
            MaxValue = max,
            TickFrequency = tick,
            UnitSuffix = unit,
            UseDecimalFormat = isDecimal,
            HasSliderValue = false,
            IsEnabled = true
        };
        item.SetValueDirect("—");
        return item;
    }

    private IEnumerable<CriterionFieldItem> AppendShopLinkPlaques(string code, IEnumerable<CriterionFieldItem> fields)
    {
        foreach (var f in fields) yield return f;
        var isTechOrPart = code is "MOT" or "CPU" or "GPU" or "RAM" or "STO" or "PSU" or "MON" or "OS" or "PRN-LAS" or "MFP" or "SCN" or "PLT" or "MOU" or "KEY" or "CAC";
        var isStationery = NewModelCategory == "Канцтовары" || code is "PAP" or "PEN" or "MUL" or "CIP";

        if (isTechOrPart)
        {
            yield return new CriterionFieldItem(OnCriterionChanged) { Key = "citilinkUrl", Label = "Ситилинк (ссылка, необязательно)", InputKind = CriterionInputKind.FreeText, IsShopLinkField = true, StartNewRow = true, IsEnabled = true };
            yield return new CriterionFieldItem(OnCriterionChanged) { Key = "rbtUrl", Label = "РБТ (ссылка, необязательно)", InputKind = CriterionInputKind.FreeText, IsShopLinkField = true, IsEnabled = true };
            yield return new CriterionFieldItem(OnCriterionChanged) { Key = "dnsUrl", Label = "DNS (ссылка, необязательно)", InputKind = CriterionInputKind.FreeText, IsShopLinkField = true, IsEnabled = true };
        }
        else if (isStationery)
        {
            yield return new CriterionFieldItem(OnCriterionChanged) { Key = "officePlanetUrl", Label = "Office Planet (ссылка, необязательно)", InputKind = CriterionInputKind.FreeText, IsShopLinkField = true, StartNewRow = true, IsEnabled = true };
            yield return new CriterionFieldItem(OnCriterionChanged) { Key = "kancmarketUrl", Label = "КАНЦМАРКЕТ (ссылка, необязательно)", InputKind = CriterionInputKind.FreeText, IsShopLinkField = true, IsEnabled = true };
        }
    }

    private void ResetCriteria()
    {
        _isSuppressingCriteriaCompose = true;
        try
        {
            foreach (var field in CriteriaFields) { field.IsEnabled = !field.IsSpacer; field.Reset(); }
            if (SelectedSubcategoryForModel?.Code == "OS") SyncOsDependentCriteria();
        }
        finally { _isSuppressingCriteriaCompose = false; }
        SyncCriteriaSections();
        NewModelName = string.Empty;
        ModelStatusMessage = "Критерии сброшены.";
    }

    private void OnCriterionChanged()
    {
        if (_isSuppressingCriteriaCompose) return;
        foreach (var field in CriteriaFields) field.IsEnabled = !field.IsSpacer;
        if (SelectedSubcategoryForModel?.Code == "OS") SyncOsDependentCriteria();
        var (displayName, _) = ComposeCurrentModelNameAndTags();
        if (!string.IsNullOrWhiteSpace(displayName)) NewModelName = displayName;
        else if (!IsModelNameManual) NewModelName = string.Empty;
    }

    private static string CleanCriterionValue(CriterionFieldItem? field)
    {
        if (field is null || field.IsSpacer) return string.Empty;
        if (field.IsSlider) return field.HasSliderValue ? field.DisplayValue : string.Empty;
        var trimmed = (field.Value ?? string.Empty).Trim();
        return trimmed is "" or "—" or "-" || CriterionFieldItem.IsHeaderOption(trimmed) ? string.Empty : trimmed;
    }

    private static string[] GetMultiValues(CriterionFieldItem? field)
    {
        if (field is null || field.IsSpacer) return [];
        if (field.ChipsetItems.Count > 0)
        {
            var checkedItems = field.ChipsetItems
                .Where(c => !c.IsGroupHeader && c.IsChecked)
                .Select(c => c.FormattedSelection)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (checkedItems.Length > 0) return checkedItems;
        }
        return (field.Value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => s is not "" and not "—" and not "-" && !CriterionFieldItem.IsHeaderOption(s)).Distinct(StringComparer.Ordinal).ToArray();
    }

    private void RebuildCriteriaFields()
    {
        _isSuppressingCriteriaCompose = true;
        CriteriaFields.Clear();
        var code = SelectedSubcategoryForModel?.Code ?? string.Empty;
        IEnumerable<CriterionFieldItem> baseFields = code switch
        {
            "MOT" or "CPU" or "GPU" or "RAM" or "STO" or "PSU" or "MON" or "OS" => BuildComponentCriteria(code),
            "PRN-LAS" or "MFP" or "SCN" or "PLT" or "MOU" or "KEY" or "CAC" => BuildEquipmentCriteria(code),
            "PAP" or "PEN" or "MUL" or "CIP" => BuildStationeryCriteria(code),
            _ when NewModelCategory == "Канцтовары" =>
            [
                CreateCombo("unit", "Единица измерения", false, false, "шт.", "пачка", "рулон", "уп.", "лист", "коробка"),
                CreateCombo("packSize", "Фасовка / размер", true, false, "Штучно", "Малая упаковка", "Коробка / блок"),
                CreateFreeText("note", "Примечание")
            ],
            _ => [CreateCombo("unit", "Единица измерения", false, false, "шт.", "пачка", "рулон", "уп.", "лист", "коробка"), CreateFreeText("note", "Примечание")]
        };

        foreach (var f in AppendShopLinkPlaques(code, baseFields)) CriteriaFields.Add(f);
        SyncCriteriaSections();
        NewModelName = string.Empty;
        _isSuppressingCriteriaCompose = false;
        OnCriterionChanged();
    }

    private (string DisplayName, string HiddenTags) ComposeCurrentModelNameAndTags()
    {
        CriterionFieldItem? Find(string key) => CriteriaFields.FirstOrDefault(f => f.Key == key && !f.IsSpacer);
        string Get(string key) => CleanCriterionValue(Find(key));
        static string WrapTags(IEnumerable<string> items) => string.Join(" ", items.Where(s => !string.IsNullOrEmpty(s)).Select(s => $"[{s}]"));

        var shopTags = new List<string>();
        foreach (var (key, prefix) in new[] { ("citilinkUrl", "Ситилинк"), ("rbtUrl", "РБТ"), ("dnsUrl", "DNS"), ("officePlanetUrl", "Office Planet"), ("kancmarketUrl", "КАНЦМАРКЕТ") })
        {
            var url = Get(key);
            if (!string.IsNullOrEmpty(url)) shopTags.Add($"{prefix}: {url}");
        }
        string MergeHiddenTags(string baseTags) => string.Join(" ", new[] { baseTags, WrapTags(shopTags) }.Where(s => !string.IsNullOrEmpty(s)));

        var code = SelectedSubcategoryForModel?.Code ?? string.Empty;
        var (display, tags) = code switch
        {
            "MOT" or "CPU" or "GPU" or "RAM" or "STO" or "PSU" or "MON" or "OS" => ComposeComponentModel(code, Find, Get, WrapTags),
            "PRN-LAS" or "MFP" or "SCN" or "PLT" or "MOU" or "KEY" or "CAC" => ComposeEquipmentModel(code, Get, WrapTags),
            "PAP" or "PEN" or "MUL" or "CIP" => ComposeStationeryModel(code, Get, WrapTags),
            _ when NewModelCategory == "Канцтовары" =>
                (string.Join(", ", new[] { SelectedSubcategoryForModel?.Name, Get("unit"), Get("packSize"), Get("note") }.Where(s => !string.IsNullOrEmpty(s))),
                 WrapTags([Get("unit"), Get("packSize"), Get("note")])),
            _ => (string.Empty, string.Empty)
        };
        return (display, MergeHiddenTags(tags));
    }

    private void SelectComponentUnit(ComponentUnitItem? unit)
    {
        if (unit is null) return;
        SelectedComponentUnit = unit;
    }

    private void AddComponentUnitToModel(ModelEntryItem? model)
    {
        if (model is null || !model.IsComponentModel) return;
        var unit = model.AddPhysicalUnit(immediateWriteOffForOs: false);
        RefreshAllComponentUnitPickers();

        ModelStatusMessage = model.IsOperatingSystem
            ? $"Добавлена лицензия ОС: {unit.InventoryNumber} ({model.Title}) — статус: Свободно (новое)."
            : $"Добавлена единица на склад: {unit.InventoryNumber} ({model.Title}).";
    }

    private void ReturnComponentUnitToWarehouse(ComponentUnitItem? unit)
    {
        if (unit is null) return;

        if (unit.IsOperatingSystem)
        {
            WriteOffComponentUnit(unit);
            ModelStatusMessage = $"Лицензия ОС {unit.InventoryNumber} не возвращается на склад и сразу списана.";
            return;
        }

        unit.IsWrittenOff = false;
        unit.IsUsed = true;
        unit.AssignedPcInventory = string.Empty;

        var compGroup = TemplateGroups.FirstOrDefault(g => g.CategoryName == "Комплектующее");
        var model = compGroup?.Templates.SelectMany(t => t.ModelEntries).FirstOrDefault(m => m.PhysicalUnits.Contains(unit));
        model?.RefreshUnitStats();

        RefreshAllComponentUnitPickers();
        ModelStatusMessage = $"Комплектующее {unit.InventoryNumber} помещено на склад с пометкой Б/У.";
    }

    private void WriteOffComponentUnit(ComponentUnitItem? unit)
    {
        if (unit is null || unit.IsWrittenOff) return;
        unit.IsWrittenOff = true;
        unit.AssignedPcInventory = unit.IsOperatingSystem ? "СПИСАНО (ОС)" : "СПИСАНО";

        var compGroup = TemplateGroups.FirstOrDefault(g => g.CategoryName == "Комплектующее");
        var model = compGroup?.Templates.SelectMany(t => t.ModelEntries).FirstOrDefault(m => m.PhysicalUnits.Contains(unit));
        model?.RefreshUnitStats();

        RefreshAllComponentUnitPickers();
        ModelStatusMessage = unit.IsOperatingSystem
            ? $"Лицензия ОС {unit.InventoryNumber} списана."
            : $"Единица комплектующего {unit.InventoryNumber} списана.";
    }

    private void AddModelToSubcategory()
    {
        if (SelectedSubcategoryForModel is null) { ModelStatusMessage = "Выберите подкатегорию."; return; }
        var (composedName, hiddenTags) = ComposeCurrentModelNameAndTags();
        var resolvedName = string.IsNullOrWhiteSpace(composedName) ? NewModelName.Trim() : composedName;
        if (string.IsNullOrWhiteSpace(resolvedName)) { ModelStatusMessage = "Укажите модель или выберите критерии."; return; }

        var year = int.TryParse(NewModelYear, out var y) ? y : 2025;
        var typeNumber = SelectedSubcategoryForModel.Category == "Комплектующее"
            ? (SelectedSubcategoryForModel.ComponentTypeNumber > 0 ? SelectedSubcategoryForModel.ComponentTypeNumber : GetComponentTypeNumber(SelectedSubcategoryForModel.Code))
            : 0;
        var modelOrderNumber = SelectedSubcategoryForModel.ModelEntries.Count + 1;

        var entry = new ModelEntryItem
        {
            ComponentCode = SelectedSubcategoryForModel.Code,
            ComponentTypeNumber = typeNumber,
            ModelOrderNumber = modelOrderNumber,
            ModelName = resolvedName,
            ReleaseYear = year,
            HiddenTags = hiddenTags
        };

        foreach (var f in CriteriaFields.Where(f => !f.IsSpacer))
        {
            var copy = new CriterionFieldItem
            {
                Key = f.Key,
                Label = f.Label,
                InputKind = f.InputKind,
                AllowMultipleSelection = f.AllowMultipleSelection,
                SupportsItemCounts = f.SupportsItemCounts,
                IsShopLinkField = f.IsShopLinkField,
                StartNewRow = f.StartNewRow,
                MinValue = f.MinValue,
                MaxValue = f.MaxValue,
                TickFrequency = f.TickFrequency,
                UnitSuffix = f.UnitSuffix,
                UseDecimalFormat = f.UseDecimalFormat,
                HasSliderValue = f.HasSliderValue,
                NumericValue = f.NumericValue
            };
            foreach (var opt in f.Options) copy.Options.Add(opt);
            copy.RebuildOptionEntries();
            copy.SetValueDirect(f.Value);
            entry.Criteria.Add(copy);

            var quantified = copy.GetQuantifiedMap();
            if (quantified.Count > 0)
                entry.QuantifiedSpecs[copy.Key] = new Dictionary<string, int>(quantified, StringComparer.OrdinalIgnoreCase);
        }

        SelectedSubcategoryForModel.ModelEntries.Insert(0, entry);
        SelectedSubcategoryForModel.Models.Insert(0, entry.Title);
        SelectedSubcategoryForModel.IsExpanded = true;

        var eqGroup = EquipmentGroups.FirstOrDefault(g => g.Code == SelectedSubcategoryForModel.Code);
        if (eqGroup is not null && !eqGroup.Models.Contains(entry.Title)) eqGroup.Models.Insert(0, entry.Title);

        if (SelectedSubcategoryForModel.Category == "Комплектующее")
        {
            RefreshPcAssemblyCatalogFromDocuments();
            RefreshAllComponentUnitPickers();
        }

        ModelStatusMessage = $"Модель «{entry.Title}» добавлена в «{SelectedSubcategoryForModel.Name}».";
        if (IsModelNameManual) NewModelName = string.Empty;
        NotifyMetrics();
    }

    public void AddTypeTemplate()
    {
        var cleanName = NewTypeName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(cleanName)) { StatusMessage = "Укажите наименование подкатегории."; return; }
        var group = TemplateGroups.FirstOrDefault(g => g.CategoryName == NewTypeCategory) ?? TemplateGroups.FirstOrDefault();
        if (group is null) return;

        var code = string.IsNullOrWhiteSpace(NewTypeCode) ? $"SUB-{TemplatesTotal + 1:00}" : NewTypeCode.Trim().ToUpperInvariant();
        var row = new TypeTemplateRow
        {
            Code = code,
            Name = cleanName,
            Category = group.CategoryName,
            Unit = string.IsNullOrWhiteSpace(NewTypeUnit) ? "шт." : NewTypeUnit.Trim(),
            InventoryDigit = group.CategoryName == "Оргтехника" ? Math.Min(9, group.Templates.Count + 1) : 0,
            ComponentTypeNumber = group.CategoryName == "Комплектующее" ? Math.Max(11, group.Templates.Count + 1) : 0,
            Notes = NewTypeNotes?.Trim() ?? string.Empty
        };
        group.Templates.Add(row);
        group.RefreshSummary();
        if (NewModelCategory == group.CategoryName) AvailableSubcategoriesForModel.Add(row);
        NewTypeCode = NewTypeName = NewTypeNotes = string.Empty;
        StatusMessage = $"Добавлена подкатегория «{cleanName}».";
        NotifyMetrics();
    }

    private void SetAllTemplatesExpanded(bool expanded)
    {
        foreach (var g in TemplateGroups) { g.IsExpanded = expanded; foreach (var t in g.Templates) t.IsExpanded = expanded; }
    }

    private void NotifyMetrics()
    {
        OnPropertyChanged(nameof(TemplatesTotal));
        NotifyEquipmentMetrics();
        NotifyStationeryMetrics();
    }
}