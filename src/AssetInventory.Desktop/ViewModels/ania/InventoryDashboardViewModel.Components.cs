using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using AssetInventory.Desktop.Models;
using CommunityToolkit.Mvvm.Input;

namespace AssetInventory.Desktop.ViewModels;

public sealed class AssemblySlotItem : ViewModelBase
{
    private readonly Action? _onChanged;
    private readonly Action? _onUnitChanged;
    private DocumentComponentEntry? _selectedComponent;
    private ComponentUnitItem? _selectedUnit;
    private int _pciCount = 1;

    public AssemblySlotItem(Action? onChanged = null, Action? onUnitChanged = null)
    {
        _onChanged = onChanged;
        _onUnitChanged = onUnitChanged;
        IncrementPciCommand = new RelayCommand(() => PciCount++);
        DecrementPciCommand = new RelayCommand(() => PciCount--);
        RemoveCommand = new RelayCommand(() =>
        {
            SelectedComponent = null;
            SelectedUnit = null;
            _onChanged?.Invoke();
        });
    }

    public int SlotIndex { get; init; } = 1;
    public string BusType { get; init; } = string.Empty;
    public string SlotCode { get; init; } = string.Empty;
    public string SlotLabel { get; init; } = string.Empty;
    public string Placeholder { get; init; } = string.Empty;
    public bool ShowPciCounter { get; init; }
    public bool CanRemove { get; init; }
    public ObservableCollection<DocumentComponentEntry> Options { get; } = [];
    public ObservableCollection<ComponentUnitItem> AvailableUnits { get; } = [];

    public DocumentComponentEntry? SelectedComponent
    {
        get => _selectedComponent;
        set
        {
            if (!SetProperty(ref _selectedComponent, value)) return;
            _onChanged?.Invoke();
        }
    }

    public ComponentUnitItem? SelectedUnit
    {
        get => _selectedUnit;
        set
        {
            if (!SetProperty(ref _selectedUnit, value)) return;
            _onUnitChanged?.Invoke();
        }
    }

    public void SetSelectedUnitSilent(ComponentUnitItem? unit)
    {
        if (ReferenceEquals(_selectedUnit, unit)) return;
        _selectedUnit = unit;
        OnPropertyChanged(nameof(SelectedUnit));
    }

    public int PciCount
    {
        get => _pciCount;
        set
        {
            var clamped = Math.Clamp(value, 1, 8);
            if (!SetProperty(ref _pciCount, clamped)) return;
            OnPropertyChanged(nameof(PciBadge));
            _onChanged?.Invoke();
        }
    }

    public string PciBadge => $"PCI ×{_pciCount}";

    public IRelayCommand IncrementPciCommand { get; }
    public IRelayCommand DecrementPciCommand { get; }
    public IRelayCommand RemoveCommand { get; }
}

public sealed class GpuPortMonitorSlotItem : ViewModelBase
{
    private readonly Action? _onChanged;
    private readonly Action? _onUnitChanged;
    private DocumentComponentEntry? _selectedMonitor;
    private ComponentUnitItem? _selectedUnit;

    public GpuPortMonitorSlotItem(Action? onChanged = null, Action? onUnitChanged = null)
    {
        _onChanged = onChanged;
        _onUnitChanged = onUnitChanged;
        ClearMonitorCommand = new RelayCommand(() =>
        {
            SelectedMonitor = null;
            SelectedUnit = null;
        });
    }

    public int GpuSlotIndex { get; init; }
    public string GpuDisplayName { get; init; } = string.Empty;
    public string PortName { get; init; } = string.Empty;
    public int PortIndex { get; init; }
    public string PortLabel { get; init; } = string.Empty;
    public string Placeholder { get; init; } = "Монитор не подключён";
    public ObservableCollection<DocumentComponentEntry> MonitorOptions { get; } = [];
    public ObservableCollection<ComponentUnitItem> AvailableUnits { get; } = [];

    public DocumentComponentEntry? SelectedMonitor
    {
        get => _selectedMonitor;
        set
        {
            if (!SetProperty(ref _selectedMonitor, value)) return;
            OnPropertyChanged(nameof(StatusLabel));
            _onChanged?.Invoke();
        }
    }

    public ComponentUnitItem? SelectedUnit
    {
        get => _selectedUnit;
        set
        {
            if (!SetProperty(ref _selectedUnit, value)) return;
            _onUnitChanged?.Invoke();
        }
    }

    public void SetSelectedUnitSilent(ComponentUnitItem? unit)
    {
        if (ReferenceEquals(_selectedUnit, unit)) return;
        _selectedUnit = unit;
        OnPropertyChanged(nameof(SelectedUnit));
    }

    public string StatusLabel => _selectedMonitor is null ? "Свободен" : "Подключён";

    public IRelayCommand ClearMonitorCommand { get; }
}

public sealed class ChipsetCheckItem : ViewModelBase
{
    private readonly Action? _onChanged;
    private bool _isChecked;
    private int _count = 1;

    public ChipsetCheckItem(Action? onChanged = null)
    {
        _onChanged = onChanged;
        IncrementCountCommand = new RelayCommand(() => Count++);
        DecrementCountCommand = new RelayCommand(() => Count--);
    }

    public string Name { get; init; } = string.Empty;
    public bool IsGroupHeader { get; init; }
    public bool ShowCount { get; init; }
    public int MinCount { get; init; } = 1;
    public int MaxCount { get; init; } = 16;
    public string HeaderCaption => Name.ToUpperInvariant();

    public IRelayCommand IncrementCountCommand { get; }
    public IRelayCommand DecrementCountCommand { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (!SetProperty(ref _isChecked, value)) return;
            if (!IsGroupHeader)
            {
                if (value && _count < MinCount)
                {
                    _count = MinCount;
                    OnPropertyChanged(nameof(Count));
                    OnPropertyChanged(nameof(CountBadge));
                }
                OnPropertyChanged(nameof(ShowCountControls));
                _onChanged?.Invoke();
            }
        }
    }

    public int Count
    {
        get => _count;
        set
        {
            var clamped = Math.Clamp(value, MinCount, MaxCount);
            if (!SetProperty(ref _count, clamped)) return;
            OnPropertyChanged(nameof(CountBadge));
            if (!IsGroupHeader && _isChecked)
                _onChanged?.Invoke();
        }
    }

    public bool ShowCountControls => !IsGroupHeader && ShowCount && IsChecked;
    public string CountBadge => $"×{_count}";
    public string FormattedSelection => ShowCount ? $"{Name} ×{_count}" : Name;

    public void SetStateSilent(bool isChecked, int count)
    {
        _isChecked = isChecked;
        _count = Math.Clamp(count, MinCount, MaxCount);
        OnPropertyChanged(nameof(IsChecked));
        OnPropertyChanged(nameof(Count));
        OnPropertyChanged(nameof(ShowCountControls));
        OnPropertyChanged(nameof(CountBadge));
    }
}

public sealed class CriterionFieldItem : ViewModelBase
{
    private readonly Action? _onChanged;
    private string _value = string.Empty;
    private double _numericValue;
    private bool _isEnabled = true, _suppressValueCallback;
    private DropdownOptionItem? _selectedOptionEntry;

    public CriterionFieldItem(Action? onChanged = null) => _onChanged = onChanged;

    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public CriterionInputKind InputKind { get; init; } = CriterionInputKind.Combo;
    public bool AllowMultipleSelection { get; init; }
    public bool SupportsItemCounts { get; init; }
    public bool IsShopLinkField { get; init; }
    public bool StartNewRow { get; init; }
    public double MinValue { get; set; }
    public double MaxValue { get; set; } = 4096;
    public double TickFrequency { get; set; } = 1;
    public string UnitSuffix { get; set; } = string.Empty;
    public bool UseDecimalFormat { get; set; }
    public bool HasSliderValue { get; set; }
    public ObservableCollection<string> Options { get; } = [];
    public ObservableCollection<DropdownOptionItem> OptionEntries { get; } = [];
    public ObservableCollection<string> SelectedValues { get; } = [];
    public ObservableCollection<ChipsetCheckItem> ChipsetItems { get; } = [];
    public Dictionary<string, int> QuantifiedValues { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool IsSlider => InputKind == CriterionInputKind.Slider;
    public bool IsFreeText => InputKind == CriterionInputKind.FreeText;
    public bool IsCombo => InputKind == CriterionInputKind.Combo;
    public bool IsSpacer => InputKind == CriterionInputKind.Spacer;
    public string MultiSelectionSummary => QuantifiedValues.Count > 0
        ? SpecQuantityParser.FormatMap(QuantifiedValues)
        : (SelectedValues.Count > 0 ? string.Join(", ", SelectedValues) : "—");
    public string DisplayValue => IsSlider ? (HasSliderValue ? FormatSliderValue(_numericValue) : "—") : (string.IsNullOrWhiteSpace(_value) ? "—" : _value.Trim());
    public bool IsEnabled { get => _isEnabled; set => SetProperty(ref _isEnabled, value); }
    public string DisplayPair => $"{Label}: {(IsSlider ? DisplayValue : Value)}";

    public DropdownOptionItem? SelectedOptionEntry
    {
        get => _selectedOptionEntry;
        set { if (value is null || value.IsHeader || !SetProperty(ref _selectedOptionEntry, value)) return; Value = value.Value; }
    }

    public IReadOnlyDictionary<string, int> GetQuantifiedMap()
    {
        if (QuantifiedValues.Count > 0)
            return new Dictionary<string, int>(QuantifiedValues, StringComparer.OrdinalIgnoreCase);

        if (ChipsetItems.Count > 0)
        {
            var dict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in ChipsetItems.Where(c => !c.IsGroupHeader && c.IsChecked))
                dict[item.Name] = SupportsItemCounts ? Math.Max(1, item.Count) : 1;
            return dict;
        }

        return SpecQuantityParser.ParseMap(_value);
    }

    public int GetCount(string itemName) => GetQuantifiedMap().GetCount(itemName);

    public static bool IsHeaderOption(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var t = text.Trim();
        return t.StartsWith("---") && t.EndsWith("---");
    }

    public static (string Name, int Count) ParseCountedToken(string token) => SpecQuantityParser.ParseToken(token);

    public void RebuildOptionEntries()
    {
        OptionEntries.Clear();
        foreach (var opt in Options) OptionEntries.Add(new DropdownOptionItem(opt, IsHeaderOption(opt)));
        SyncSelectedOptionEntry();
    }

    public void ReplaceOptions(IEnumerable<string> newOptions, bool preserveCurrentIfValid = true)
    {
        var list = newOptions.Where(o => !string.IsNullOrEmpty(o)).Distinct(StringComparer.Ordinal).ToList();
        if (!list.Contains("—")) list.Insert(0, "—");
        if (Options.SequenceEqual(list)) return;

        _suppressValueCallback = true;
        try
        {
            Options.Clear();
            foreach (var o in list) Options.Add(o);
            RebuildOptionEntries();
            if (!preserveCurrentIfValid || !Options.Contains(_value) || IsHeaderOption(_value))
            {
                _value = "—";
                SyncSelectedOptionEntry();
                OnPropertyChanged(nameof(Value)); OnPropertyChanged(nameof(DisplayValue)); OnPropertyChanged(nameof(DisplayPair));
            }
        }
        finally { _suppressValueCallback = false; }
    }

    private void SyncSelectedOptionEntry()
    {
        var match = OptionEntries.FirstOrDefault(e => e.IsSelectable && e.Value == _value)
                    ?? OptionEntries.FirstOrDefault(e => e.IsSelectable && e.Value == "—")
                    ?? OptionEntries.FirstOrDefault(e => e.IsSelectable);
        if (!ReferenceEquals(_selectedOptionEntry, match)) { _selectedOptionEntry = match; OnPropertyChanged(nameof(SelectedOptionEntry)); }
    }

    private string FormatSliderValue(double value)
    {
        if (string.Equals(UnitSuffix, "ГБ", StringComparison.Ordinal))
        {
            var gb = (int)Math.Round(value);
            return gb >= 1024 && gb % 1024 == 0 ? $"{gb / 1024} ТБ" : $"{gb} ГБ";
        }
        return UseDecimalFormat ? $"{value:0.0} {UnitSuffix}".Trim() : $"{(int)Math.Round(value)} {UnitSuffix}".Trim();
    }

    public void RebuildChipsetItemsFromOptions()
    {
        ChipsetItems.Clear();
        foreach (var opt in Options)
        {
            if (string.IsNullOrWhiteSpace(opt) || opt is "—" or "-") continue;
            var isHeader = IsHeaderOption(opt);
            var item = new ChipsetCheckItem(SyncSelectedValuesFromChipsetItems)
            {
                Name = isHeader ? opt.Trim('-', ' ') : opt,
                IsGroupHeader = isHeader,
                ShowCount = !isHeader && SupportsItemCounts,
                MinCount = 1,
                MaxCount = 16
            };
            if (!isHeader)
            {
                if (QuantifiedValues.TryGetValue(item.Name, out var qty) && qty > 0)
                {
                    item.SetStateSilent(true, qty);
                }
                else
                {
                    var match = SelectedValues
                        .Select(ParseCountedToken)
                        .FirstOrDefault(p => string.Equals(p.Name, item.Name, StringComparison.OrdinalIgnoreCase));
                    if (!string.IsNullOrEmpty(match.Name))
                        item.SetStateSilent(true, match.Count);
                }
            }
            ChipsetItems.Add(item);
        }
        OnPropertyChanged(nameof(MultiSelectionSummary));
    }

    public void SyncSelectedValuesFromChipsetItems()
    {
        if (!AllowMultipleSelection || _suppressValueCallback) return;

        QuantifiedValues.Clear();
        foreach (var c in ChipsetItems.Where(c => !c.IsGroupHeader && c.IsChecked))
            QuantifiedValues[c.Name] = SupportsItemCounts ? Math.Max(1, c.Count) : 1;

        var checkedEntries = QuantifiedValues
            .Select(kvp => SupportsItemCounts ? $"{kvp.Key} ×{kvp.Value}" : kvp.Key)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        _suppressValueCallback = true;
        try
        {
            SelectedValues.Clear();
            foreach (var entry in checkedEntries) SelectedValues.Add(entry);
            _value = checkedEntries.Count > 0 ? string.Join(", ", checkedEntries) : "—";
            OnPropertyChanged(nameof(Value)); OnPropertyChanged(nameof(MultiSelectionSummary)); OnPropertyChanged(nameof(DisplayValue)); OnPropertyChanged(nameof(DisplayPair));
        }
        finally { _suppressValueCallback = false; }
        _onChanged?.Invoke();
    }

    public double NumericValue
    {
        get => _numericValue;
        set
        {
            if (!SetProperty(ref _numericValue, value)) return;
            HasSliderValue = true;
            _value = FormatSliderValue(value);
            OnPropertyChanged(nameof(Value)); OnPropertyChanged(nameof(DisplayValue)); OnPropertyChanged(nameof(DisplayPair));
            if (!_suppressValueCallback) _onChanged?.Invoke();
        }
    }

    public string Value
    {
        get => IsSpacer ? string.Empty : AllowMultipleSelection ? MultiSelectionSummary : IsSlider ? (HasSliderValue ? FormatSliderValue(_numericValue) : "—") : (string.IsNullOrWhiteSpace(_value) ? "—" : _value);
        set
        {
            if (IsSpacer) return;
            if (value is null && InputKind == CriterionInputKind.Combo && Options.Count > 0) return;
            var normalized = string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();
            if (IsHeaderOption(normalized)) return;

            if (AllowMultipleSelection) { SetValueDirect(normalized); if (!_suppressValueCallback) _onChanged?.Invoke(); return; }
            if (InputKind == CriterionInputKind.Combo && Options.Count > 0 && !Options.Contains(normalized))
                normalized = Options.Contains("—") ? "—" : Options.FirstOrDefault(o => !IsHeaderOption(o)) ?? "—";

            if (SetProperty(ref _value, normalized))
            {
                SyncSelectedOptionEntry();
                OnPropertyChanged(nameof(DisplayValue)); OnPropertyChanged(nameof(DisplayPair));
                if (!_suppressValueCallback) _onChanged?.Invoke();
            }
        }
    }

    public void SetValueDirect(string value)
    {
        if (IsSpacer) return;
        var normalized = string.IsNullOrWhiteSpace(value) || IsHeaderOption(value) ? "—" : value.Trim();
        if (!AllowMultipleSelection && InputKind == CriterionInputKind.Combo && Options.Count > 0 && !Options.Contains(normalized))
            normalized = Options.Contains("—") ? "—" : Options.FirstOrDefault(o => !IsHeaderOption(o)) ?? "—";

        _suppressValueCallback = true;
        try
        {
            if (AllowMultipleSelection)
            {
                QuantifiedValues.Clear();
                SelectedValues.Clear();
                if (normalized is not "—" and not "-")
                {
                    foreach (var p in normalized.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        var parsed = ParseCountedToken(p);
                        var count = SupportsItemCounts ? Math.Max(1, parsed.Count) : 1;
                        QuantifiedValues[parsed.Name] = count;
                        var formatted = SupportsItemCounts ? $"{parsed.Name} ×{count}" : parsed.Name;
                        if (!SelectedValues.Contains(formatted)) SelectedValues.Add(formatted);
                    }
                }
                _value = MultiSelectionSummary;
                foreach (var c in ChipsetItems)
                {
                    if (c.IsGroupHeader) continue;
                    if (QuantifiedValues.TryGetValue(c.Name, out var qty))
                        c.SetStateSilent(true, qty);
                    else
                        c.SetStateSilent(false, 1);
                }
            }
            else { _value = normalized; SyncSelectedOptionEntry(); }
            OnPropertyChanged(nameof(Value)); OnPropertyChanged(nameof(MultiSelectionSummary)); OnPropertyChanged(nameof(DisplayValue)); OnPropertyChanged(nameof(DisplayPair));
        }
        finally { _suppressValueCallback = false; }
    }

    public void Reset()
    {
        if (IsSpacer) return;
        _suppressValueCallback = true;
        try
        {
            if (IsSlider) { HasSliderValue = false; _numericValue = MinValue; _value = "—"; OnPropertyChanged(nameof(NumericValue)); }
            else if (IsFreeText) _value = string.Empty;
            else if (AllowMultipleSelection)
            {
                QuantifiedValues.Clear();
                SelectedValues.Clear();
                foreach (var c in ChipsetItems) if (!c.IsGroupHeader) c.SetStateSilent(false, 1);
                _value = "—";
            }
            else { _value = Options.Contains("—") ? "—" : Options.FirstOrDefault(o => !IsHeaderOption(o)) ?? "—"; SyncSelectedOptionEntry(); }
            OnPropertyChanged(nameof(Value)); OnPropertyChanged(nameof(MultiSelectionSummary)); OnPropertyChanged(nameof(DisplayValue)); OnPropertyChanged(nameof(DisplayPair));
        }
        finally { _suppressValueCallback = false; }
    }
}

public partial class InventoryDashboardViewModel
{
    private bool _isRebuildingAssemblySlots;
    private bool _isSyncingUnitPickers;
    private string _selectedPlatformFilter = "Intel";
    private MotherboardSpec? _selectedMotherboard;
    private ProcessorSpec? _selectedProcessor;
    private GraphicsCardSpec? _selectedGpu;
    private MemoryModuleSpec? _selectedRam;
    private StorageDriveSpec? _selectedStorage;
    private PowerSupplySpec? _selectedPsu;

    private DocumentComponentEntry? _assemblyBoard;
    private DocumentComponentEntry? _assemblyCpu;
    private DocumentComponentEntry? _assemblyRam;
    private DocumentComponentEntry? _assemblyPsu;
    private DocumentComponentEntry? _assemblyGpu;
    private DocumentComponentEntry? _assemblyStorage;
    private DocumentComponentEntry? _assemblyMonitor;
    private DocumentComponentEntry? _assemblyMouse;
    private DocumentComponentEntry? _assemblyKeyboard;
    private DocumentComponentEntry? _assemblyOs;

    private string _pcCompatibilityMessage = "Выберите комплектующие из «Акты и ревизия».";
    private bool _isPcAssemblyCompatible;

    public ObservableCollection<string> PlatformOptions { get; } = ["Intel", "AMD"];
    public ObservableCollection<MotherboardSpec> Motherboards { get; } = [];
    public ObservableCollection<ProcessorSpec> Processors { get; } = [];
    public ObservableCollection<GraphicsCardSpec> GraphicsCards { get; } = [];
    public ObservableCollection<MemoryModuleSpec> MemoryModules { get; } = [];
    public ObservableCollection<StorageDriveSpec> StorageDrives { get; } = [];
    public ObservableCollection<PowerSupplySpec> PowerSupplies { get; } = [];
    public ObservableCollection<MonitorSpecRow> Monitors { get; } = [];
    public ObservableCollection<MouseSpecRow> Mice { get; } = [];
    public ObservableCollection<KeyboardSpecRow> Keyboards { get; } = [];

    public ObservableCollection<DocumentComponentEntry> DocumentMotherboards { get; } = [];
    public ObservableCollection<DocumentComponentEntry> DocumentProcessors { get; } = [];
    public ObservableCollection<DocumentComponentEntry> DocumentMemoryModules { get; } = [];
    public ObservableCollection<DocumentComponentEntry> DocumentPowerSupplies { get; } = [];
    public ObservableCollection<DocumentComponentEntry> DocumentGraphicsCards { get; } = [];
    public ObservableCollection<DocumentComponentEntry> DocumentStorageDrives { get; } = [];
    public ObservableCollection<DocumentComponentEntry> DocumentMonitors { get; } = [];
    public ObservableCollection<DocumentComponentEntry> DocumentMice { get; } = [];
    public ObservableCollection<DocumentComponentEntry> DocumentKeyboards { get; } = [];
    public ObservableCollection<DocumentComponentEntry> DocumentOperatingSystems { get; } = [];
    public ObservableCollection<CompatibilityCheckLine> PcCompatibilityLines { get; } = [];

    public ObservableCollection<AssemblySlotItem> AssemblyRamSlots { get; } = [];
    public ObservableCollection<AssemblySlotItem> AssemblyStorageSlots { get; } = [];
    public ObservableCollection<AssemblySlotItem> AssemblyGpuSlots { get; } = [];
    public ObservableCollection<GpuPortMonitorSlotItem> AssemblyGpuPortSlots { get; } = [];

    public string AssemblyRamSlotsSummary =>
        $"ОЗУ: {AssemblyRamSlots.Count(s => s.SelectedComponent is not null)} / {Math.Max(1, MatrixPcCompatibilityValidator.ExtractBoardMemorySlots(AssemblyBoard))} слотов";

    public string AssemblyStorageSlotsSummary
    {
        get
        {
            var totalSlots = AssemblyStorageSlots.Count;
            var occupiedSlots = AssemblyStorageSlots.Count(s => s.SelectedComponent is not null);
            return $"Накопителей: {occupiedSlots} / {totalSlots} разъёмов";
        }
    }

    public string AssemblyGpuSlotsSummary
    {
        get
        {
            var totalPci = AssemblyGpuSlots.Count;
            var occupiedPci = AssemblyGpuSlots.Count(s => s.SelectedComponent is not null);
            return $"Видеокарт: {occupiedPci} / {totalPci} PCI";
        }
    }

    public string AssemblyGpuPortsSummary
    {
        get
        {
            var totalPorts = AssemblyGpuPortSlots.Count;
            var connected = AssemblyGpuPortSlots.Count(p => p.SelectedMonitor is not null);
            return $"Портов: {totalPorts} · Мониторов подключено: {connected}";
        }
    }

    public bool HasGpuPortSlots => AssemblyGpuPortSlots.Count > 0;

    public string SelectedPlatformFilter { get => _selectedPlatformFilter; set => SetProperty(ref _selectedPlatformFilter, value); }
    public MotherboardSpec? SelectedMotherboard { get => _selectedMotherboard; set => SetProperty(ref _selectedMotherboard, value); }
    public ProcessorSpec? SelectedProcessor { get => _selectedProcessor; set => SetProperty(ref _selectedProcessor, value); }
    public GraphicsCardSpec? SelectedGpu { get => _selectedGpu; set => SetProperty(ref _selectedGpu, value); }
    public MemoryModuleSpec? SelectedRam { get => _selectedRam; set => SetProperty(ref _selectedRam, value); }
    public StorageDriveSpec? SelectedStorage { get => _selectedStorage; set => SetProperty(ref _selectedStorage, value); }
    public PowerSupplySpec? SelectedPsu { get => _selectedPsu; set => SetProperty(ref _selectedPsu, value); }

    public DocumentComponentEntry? AssemblyBoard
    {
        get => _assemblyBoard;
        set
        {
            if (!SetProperty(ref _assemblyBoard, value)) return;
            SyncDynamicAssemblySlots(preserveExisting: true);
            RefreshAllComponentUnitPickers();
            EvaluatePcAssemblyCompatibility();
        }
    }

    public DocumentComponentEntry? AssemblyCpu
    {
        get => _assemblyCpu;
        set
        {
            if (!SetProperty(ref _assemblyCpu, value)) return;
            RefreshAllComponentUnitPickers();
            EvaluatePcAssemblyCompatibility();
        }
    }

    public DocumentComponentEntry? AssemblyRam
    {
        get => _assemblyRam;
        set
        {
            if (!SetProperty(ref _assemblyRam, value)) return;
            RefreshAllComponentUnitPickers();
            EvaluatePcAssemblyCompatibility();
        }
    }

    public DocumentComponentEntry? AssemblyPsu
    {
        get => _assemblyPsu;
        set
        {
            if (!SetProperty(ref _assemblyPsu, value)) return;
            RefreshAllComponentUnitPickers();
            EvaluatePcAssemblyCompatibility();
        }
    }

    public DocumentComponentEntry? AssemblyGpu
    {
        get => _assemblyGpu;
        set
        {
            if (!SetProperty(ref _assemblyGpu, value)) return;
            RefreshAllComponentUnitPickers();
            EvaluatePcAssemblyCompatibility();
        }
    }

    public DocumentComponentEntry? AssemblyStorage
    {
        get => _assemblyStorage;
        set
        {
            if (!SetProperty(ref _assemblyStorage, value)) return;
            RefreshAllComponentUnitPickers();
            EvaluatePcAssemblyCompatibility();
        }
    }

    public DocumentComponentEntry? AssemblyMonitor
    {
        get => _assemblyMonitor;
        set
        {
            if (!SetProperty(ref _assemblyMonitor, value)) return;
            RefreshAllComponentUnitPickers();
            EvaluatePcAssemblyCompatibility();
        }
    }

    public DocumentComponentEntry? AssemblyMouse
    {
        get => _assemblyMouse;
        set
        {
            if (!SetProperty(ref _assemblyMouse, value)) return;
            RefreshAllComponentUnitPickers();
            EvaluatePcAssemblyCompatibility();
        }
    }

    public DocumentComponentEntry? AssemblyKeyboard
    {
        get => _assemblyKeyboard;
        set
        {
            if (!SetProperty(ref _assemblyKeyboard, value)) return;
            RefreshAllComponentUnitPickers();
            EvaluatePcAssemblyCompatibility();
        }
    }

    public DocumentComponentEntry? AssemblyOs
    {
        get => _assemblyOs;
        set
        {
            if (!SetProperty(ref _assemblyOs, value)) return;
            RefreshAllComponentUnitPickers();
            EvaluatePcAssemblyCompatibility();
        }
    }

    public string PcCompatibilityMessage { get => _pcCompatibilityMessage; set => SetProperty(ref _pcCompatibilityMessage, value); }
    public bool IsPcAssemblyCompatible { get => _isPcAssemblyCompatible; set => SetProperty(ref _isPcAssemblyCompatible, value); }

    public void RefreshPcAssemblyCatalogFromDocuments()
    {
        var compGroup = TemplateGroups.FirstOrDefault(g => g.CategoryName == "Комплектующее");

        void Fill(string code, ObservableCollection<DocumentComponentEntry> target)
        {
            var prevTitle = target.FirstOrDefault()?.DisplayName;
            target.Clear();
            var tpl = compGroup?.Templates.FirstOrDefault(t => t.Code == code);
            if (tpl is null) return;

            foreach (var entry in tpl.ModelEntries)
            {
                var critDict = entry.Criteria
                    .Where(c => !c.IsSpacer)
                    .ToDictionary(c => c.Key, c => c.Value ?? string.Empty, StringComparer.OrdinalIgnoreCase);

                var ports = entry.GetSpecQuantities("ports");
                target.Add(new DocumentComponentEntry
                {
                    Code = code,
                    Title = entry.Title,
                    ModelName = entry.ModelName,
                    ReleaseYear = entry.ReleaseYear,
                    Criteria = critDict,
                    VideoPorts = new Dictionary<string, int>(ports, StringComparer.OrdinalIgnoreCase)
                });
            }

            if (target.Count == 0 && tpl.Models.Count > 0)
            {
                foreach (var m in tpl.Models)
                {
                    target.Add(new DocumentComponentEntry
                    {
                        Code = code,
                        Title = m,
                        ModelName = m,
                        ReleaseYear = 2024
                    });
                }
            }

            if (!string.IsNullOrWhiteSpace(prevTitle))
            {
                var matched = target.FirstOrDefault(x => x.DisplayName == prevTitle);
                if (matched is not null)
                    target.Move(target.IndexOf(matched), 0);
            }
        }

        Fill("MOT", DocumentMotherboards);
        Fill("CPU", DocumentProcessors);
        Fill("RAM", DocumentMemoryModules);
        Fill("PSU", DocumentPowerSupplies);
        Fill("GPU", DocumentGraphicsCards);
        Fill("STO", DocumentStorageDrives);
        Fill("MON", DocumentMonitors);
        Fill("MOU", DocumentMice);
        Fill("KEY", DocumentKeyboards);
        Fill("OS", DocumentOperatingSystems);

        _isRebuildingAssemblySlots = true;
        try
        {
            _assemblyBoard = DocumentMotherboards.FirstOrDefault(x => x.DisplayName == _assemblyBoard?.DisplayName) ?? DocumentMotherboards.FirstOrDefault();
            OnPropertyChanged(nameof(AssemblyBoard));

            _assemblyCpu = DocumentProcessors.FirstOrDefault(x => x.DisplayName == _assemblyCpu?.DisplayName) ?? DocumentProcessors.FirstOrDefault();
            OnPropertyChanged(nameof(AssemblyCpu));

            _assemblyPsu = DocumentPowerSupplies.FirstOrDefault(x => x.DisplayName == _assemblyPsu?.DisplayName) ?? DocumentPowerSupplies.FirstOrDefault();
            OnPropertyChanged(nameof(AssemblyPsu));

            _assemblyStorage = DocumentStorageDrives.FirstOrDefault(x => x.DisplayName == _assemblyStorage?.DisplayName) ?? DocumentStorageDrives.FirstOrDefault();
            OnPropertyChanged(nameof(AssemblyStorage));

            _assemblyMonitor = DocumentMonitors.FirstOrDefault(x => x.DisplayName == _assemblyMonitor?.DisplayName) ?? DocumentMonitors.FirstOrDefault();
            OnPropertyChanged(nameof(AssemblyMonitor));

            _assemblyMouse = DocumentMice.FirstOrDefault(x => x.DisplayName == _assemblyMouse?.DisplayName) ?? DocumentMice.FirstOrDefault();
            OnPropertyChanged(nameof(AssemblyMouse));

            _assemblyKeyboard = DocumentKeyboards.FirstOrDefault(x => x.DisplayName == _assemblyKeyboard?.DisplayName) ?? DocumentKeyboards.FirstOrDefault();
            OnPropertyChanged(nameof(AssemblyKeyboard));

            _assemblyOs = DocumentOperatingSystems.FirstOrDefault(x => x.DisplayName == _assemblyOs?.DisplayName) ?? DocumentOperatingSystems.FirstOrDefault();
            OnPropertyChanged(nameof(AssemblyOs));
        }
        finally
        {
            _isRebuildingAssemblySlots = false;
        }

        SyncDynamicAssemblySlots(preserveExisting: true);
        RefreshAllComponentUnitPickers();
        EvaluatePcAssemblyCompatibility();
    }

    private void SyncDynamicAssemblySlots(bool preserveExisting)
    {
        if (_isRebuildingAssemblySlots) return;
        _isRebuildingAssemblySlots = true;
        try
        {
            var maxRamSlots = Math.Max(1, MatrixPcCompatibilityValidator.ExtractBoardMemorySlots(AssemblyBoard));
            var existingRams = preserveExisting
                ? AssemblyRamSlots.Select(s => (s.SelectedComponent, s.SelectedUnit)).Where(x => x.SelectedComponent is not null).ToList()
                : [];
            if (existingRams.Count == 0 && DocumentMemoryModules.Count > 0)
                existingRams.Add((DocumentMemoryModules.FirstOrDefault(x => x.DisplayName == _assemblyRam?.DisplayName) ?? DocumentMemoryModules.First(), null));

            var ramCountToShow = Math.Clamp(existingRams.Count + 1, 1, maxRamSlots);
            AssemblyRamSlots.Clear();
            for (var i = 0; i < ramCountToShow; i++)
            {
                var slot = new AssemblySlotItem(OnDynamicSlotChanged, OnDynamicUnitChanged)
                {
                    SlotIndex = i + 1,
                    SlotCode = "RAM",
                    SlotLabel = $"Слот ОЗУ #{i + 1}",
                    Placeholder = $"RAM #{i + 1}: ОЗУ",
                    ShowPciCounter = false,
                    CanRemove = i > 0
                };
                foreach (var m in DocumentMemoryModules) slot.Options.Add(m);
                var matched = i < existingRams.Count
                    ? DocumentMemoryModules.FirstOrDefault(x => x.DisplayName == existingRams[i].SelectedComponent?.DisplayName)
                    : null;
                slot.SelectedComponent = matched;
                if (i < existingRams.Count)
                    slot.SetSelectedUnitSilent(existingRams[i].SelectedUnit);
                AssemblyRamSlots.Add(slot);
            }

            var boardStorageDescriptors = MatrixPcCompatibilityValidator.ExtractBoardStorageSlotList(AssemblyBoard);
            var previousStoragesBySlot = preserveExisting
                ? AssemblyStorageSlots.ToDictionary(s => s.SlotIndex, s => (s.SelectedComponent, s.SelectedUnit))
                : new Dictionary<int, (DocumentComponentEntry?, ComponentUnitItem?)>();

            AssemblyStorageSlots.Clear();
            foreach (var desc in boardStorageDescriptors)
            {
                var compatibleDrives = DocumentStorageDrives
                    .Where(st => MatrixPcCompatibilityValidator.IsStorageCompatibleWithSlot(desc.InterfaceType, st))
                    .ToList();
                if (compatibleDrives.Count == 0)
                    compatibleDrives = DocumentStorageDrives.ToList();

                var slot = new AssemblySlotItem(OnDynamicSlotChanged, OnDynamicUnitChanged)
                {
                    SlotIndex = desc.Index,
                    BusType = desc.InterfaceType,
                    SlotCode = "STO",
                    SlotLabel = desc.Label,
                    Placeholder = $"Выберите накопитель для {desc.InterfaceType}",
                    ShowPciCounter = false,
                    CanRemove = true
                };
                foreach (var st in compatibleDrives) slot.Options.Add(st);

                if (previousStoragesBySlot.TryGetValue(desc.Index, out var prevSto) && prevSto.Item1 is not null)
                {
                    slot.SelectedComponent = compatibleDrives.FirstOrDefault(x => x.DisplayName == prevSto.Item1.DisplayName);
                    slot.SetSelectedUnitSilent(prevSto.Item2);
                }
                else if (desc.Index == 1 && _assemblyStorage is not null)
                {
                    slot.SelectedComponent = compatibleDrives.FirstOrDefault(x => x.DisplayName == _assemblyStorage.DisplayName);
                }

                AssemblyStorageSlots.Add(slot);
            }

            var boardPciDescriptors = MatrixPcCompatibilityValidator.ExtractBoardPciSlotList(AssemblyBoard);
            var previousGpusBySlot = preserveExisting
                ? AssemblyGpuSlots.ToDictionary(s => s.SlotIndex, s => (s.SelectedComponent, s.SelectedUnit))
                : new Dictionary<int, (DocumentComponentEntry?, ComponentUnitItem?)>();

            AssemblyGpuSlots.Clear();
            foreach (var desc in boardPciDescriptors)
            {
                var compatibleGpus = DocumentGraphicsCards
                    .Where(g => MatrixPcCompatibilityValidator.IsGpuCompatibleWithSlot(desc.BusType, g))
                    .ToList();
                if (compatibleGpus.Count == 0)
                    compatibleGpus = DocumentGraphicsCards.ToList();

                var slot = new AssemblySlotItem(OnDynamicSlotChanged, OnDynamicUnitChanged)
                {
                    SlotIndex = desc.Index,
                    BusType = desc.BusType,
                    SlotCode = "GPU",
                    SlotLabel = desc.Label,
                    Placeholder = $"Выберите GPU для {desc.BusType}",
                    ShowPciCounter = false,
                    CanRemove = true
                };
                foreach (var g in compatibleGpus) slot.Options.Add(g);

                if (previousGpusBySlot.TryGetValue(desc.Index, out var prevGpu) && prevGpu.Item1 is not null)
                {
                    slot.SelectedComponent = compatibleGpus.FirstOrDefault(x => x.DisplayName == prevGpu.Item1.DisplayName);
                    slot.SetSelectedUnitSilent(prevGpu.Item2);
                }
                else if (desc.Index == 1 && _assemblyGpu is not null)
                {
                    slot.SelectedComponent = compatibleGpus.FirstOrDefault(x => x.DisplayName == _assemblyGpu.DisplayName);
                }

                AssemblyGpuSlots.Add(slot);
            }

            var previousBindings = preserveExisting
                ? AssemblyGpuPortSlots.ToDictionary(
                    p => (p.GpuSlotIndex, p.PortName, p.PortIndex),
                    p => (p.SelectedMonitor, p.SelectedUnit))
                : new Dictionary<(int, string, int), (DocumentComponentEntry?, ComponentUnitItem?)>();

            AssemblyGpuPortSlots.Clear();
            foreach (var gpuSlot in AssemblyGpuSlots.Where(s => s.SelectedComponent is not null))
            {
                var gpu = gpuSlot.SelectedComponent!;
                var portsMap = MatrixPcCompatibilityValidator.ExtractGpuPortsMap(gpu);
                if (portsMap.Count == 0)
                    portsMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["HDMI"] = 1 };

                foreach (var portKvp in portsMap)
                {
                    var portName = SpecQuantityParser.NormalizeKey(portKvp.Key);
                    var count = Math.Clamp(portKvp.Value, 1, 8);
                    for (var pIdx = 1; pIdx <= count; pIdx++)
                    {
                        var portSlot = new GpuPortMonitorSlotItem(OnPortMonitorChanged, OnDynamicUnitChanged)
                        {
                            GpuSlotIndex = gpuSlot.SlotIndex,
                            GpuDisplayName = gpu.DisplayName,
                            PortName = portName,
                            PortIndex = pIdx,
                            PortLabel = $"PCI #{gpuSlot.SlotIndex} · {portName} #{pIdx}",
                            Placeholder = $"Монитор для {portName} #{pIdx}"
                        };

                        foreach (var mon in DocumentMonitors)
                            portSlot.MonitorOptions.Add(mon);

                        if (previousBindings.TryGetValue((gpuSlot.SlotIndex, portName, pIdx), out var prevMon) && prevMon.Item1 is not null)
                        {
                            portSlot.SelectedMonitor = DocumentMonitors.FirstOrDefault(m => m.DisplayName == prevMon.Item1.DisplayName);
                            portSlot.SetSelectedUnitSilent(prevMon.Item2);
                        }

                        AssemblyGpuPortSlots.Add(portSlot);
                    }
                }
            }

            _assemblyRam = AssemblyRamSlots.FirstOrDefault(s => s.SelectedComponent is not null)?.SelectedComponent;
            _assemblyStorage = AssemblyStorageSlots.FirstOrDefault(s => s.SelectedComponent is not null)?.SelectedComponent;
            _assemblyGpu = AssemblyGpuSlots.FirstOrDefault(s => s.SelectedComponent is not null)?.SelectedComponent;
            _assemblyMonitor = AssemblyGpuPortSlots.FirstOrDefault(p => p.SelectedMonitor is not null)?.SelectedMonitor ?? _assemblyMonitor;

            OnPropertyChanged(nameof(AssemblyRam));
            OnPropertyChanged(nameof(AssemblyStorage));
            OnPropertyChanged(nameof(AssemblyGpu));
            OnPropertyChanged(nameof(AssemblyMonitor));
            OnPropertyChanged(nameof(AssemblyRamSlotsSummary));
            OnPropertyChanged(nameof(AssemblyStorageSlotsSummary));
            OnPropertyChanged(nameof(AssemblyGpuSlotsSummary));
            OnPropertyChanged(nameof(AssemblyGpuPortsSummary));
            OnPropertyChanged(nameof(HasGpuPortSlots));
        }
        finally
        {
            _isRebuildingAssemblySlots = false;
        }
    }

    private void OnDynamicSlotChanged()
    {
        if (_isRebuildingAssemblySlots) return;
        SyncDynamicAssemblySlots(preserveExisting: true);
        RefreshAllComponentUnitPickers();
        EvaluatePcAssemblyCompatibility();
    }

    private void OnDynamicUnitChanged()
    {
        if (_isRebuildingAssemblySlots || _isSyncingUnitPickers) return;
        RefreshAllComponentUnitPickers();
    }

    private void OnPortMonitorChanged()
    {
        if (_isRebuildingAssemblySlots) return;
        _assemblyMonitor = AssemblyGpuPortSlots.FirstOrDefault(p => p.SelectedMonitor is not null)?.SelectedMonitor ?? _assemblyMonitor;
        OnPropertyChanged(nameof(AssemblyMonitor));
        OnPropertyChanged(nameof(AssemblyGpuPortsSummary));
        RefreshAllComponentUnitPickers();
        EvaluatePcAssemblyCompatibility();
    }

    public IReadOnlyList<DocumentComponentEntry> GetSelectedAssemblyRams() =>
        AssemblyRamSlots.Select(s => s.SelectedComponent).Where(c => c is not null).Cast<DocumentComponentEntry>().ToList();

    public IReadOnlyList<DocumentComponentEntry> GetSelectedAssemblyStorages() =>
        AssemblyStorageSlots.Select(s => s.SelectedComponent).Where(c => c is not null).Cast<DocumentComponentEntry>().ToList();

    public IReadOnlyList<string> GetSelectedAssemblyStorageSlotInterfaces() =>
        AssemblyStorageSlots.Where(s => s.SelectedComponent is not null).Select(s => s.BusType).ToList();

    public IReadOnlyList<DocumentComponentEntry> GetSelectedAssemblyGpus() =>
        AssemblyGpuSlots.Select(s => s.SelectedComponent).Where(c => c is not null).Cast<DocumentComponentEntry>().ToList();

    public IReadOnlyList<int> GetSelectedAssemblyGpuPciCounts() =>
        AssemblyGpuSlots.Where(s => s.SelectedComponent is not null).Select(s => Math.Max(1, s.PciCount)).ToList();

    public IReadOnlyList<string> GetSelectedAssemblyGpuBusTypes() =>
        AssemblyGpuSlots.Where(s => s.SelectedComponent is not null).Select(s => s.BusType).ToList();

    public IReadOnlyList<GpuPortMonitorBinding> GetSelectedGpuPortBindings() =>
        AssemblyGpuPortSlots
            .Select(p => new GpuPortMonitorBinding(p.GpuSlotIndex, p.GpuDisplayName, p.PortName, p.PortIndex, p.SelectedMonitor))
            .ToList();

    public void EvaluatePcAssemblyCompatibility()
    {
        var activeRams = GetSelectedAssemblyRams();
        var activeStorages = GetSelectedAssemblyStorages();
        var storageSlotInterfaces = GetSelectedAssemblyStorageSlotInterfaces();
        var activeGpus = GetSelectedAssemblyGpus();
        var gpuPciCounts = GetSelectedAssemblyGpuPciCounts();
        var gpuBusTypes = GetSelectedAssemblyGpuBusTypes();
        var bindings = GetSelectedGpuPortBindings();

        _assemblyRam = activeRams.FirstOrDefault();
        _assemblyStorage = activeStorages.FirstOrDefault();
        _assemblyGpu = activeGpus.FirstOrDefault();
        OnPropertyChanged(nameof(AssemblyRamSlotsSummary));
        OnPropertyChanged(nameof(AssemblyStorageSlotsSummary));
        OnPropertyChanged(nameof(AssemblyGpuSlotsSummary));
        OnPropertyChanged(nameof(AssemblyGpuPortsSummary));
        OnPropertyChanged(nameof(HasGpuPortSlots));

        var report = MatrixPcCompatibilityValidator.ValidateFromDocuments(
            AssemblyBoard,
            AssemblyCpu,
            _assemblyRam,
            AssemblyPsu,
            _assemblyGpu,
            _assemblyStorage,
            AssemblyMonitor,
            AssemblyMouse,
            AssemblyKeyboard,
            AssemblyOs,
            activeRams,
            activeGpus,
            gpuPciCounts,
            bindings,
            gpuBusTypes,
            activeStorages,
            storageSlotInterfaces);

        IsPcAssemblyCompatible = report.IsValidForAssembly;
        PcCompatibilityMessage = report.Summary;

        PcCompatibilityLines.Clear();
        foreach (var line in report.Lines)
            PcCompatibilityLines.Add(line);
    }

    private void LoadComponentSnapshot(DbCatalogSnapshot s)
    {
        Motherboards.Clear(); foreach (var x in s.Motherboards) Motherboards.Add(x);
        Processors.Clear(); foreach (var x in s.Processors) Processors.Add(x);
        GraphicsCards.Clear(); foreach (var x in s.GraphicsCards) GraphicsCards.Add(x);
        MemoryModules.Clear(); foreach (var x in s.MemoryModules) MemoryModules.Add(x);
        StorageDrives.Clear(); foreach (var x in s.StorageDrives) StorageDrives.Add(x);
        PowerSupplies.Clear(); foreach (var x in s.PowerSupplies) PowerSupplies.Add(x);
        Monitors.Clear(); foreach (var x in s.Monitors) Monitors.Add(x);
        Mice.Clear(); foreach (var x in s.Mice) Mice.Add(x);
        Keyboards.Clear(); foreach (var x in s.Keyboards) Keyboards.Add(x);

        SelectedMotherboard = Motherboards.FirstOrDefault();
        SelectedProcessor = Processors.FirstOrDefault();
        SelectedGpu = GraphicsCards.FirstOrDefault();
        SelectedRam = MemoryModules.FirstOrDefault();
        SelectedStorage = StorageDrives.FirstOrDefault();
        SelectedPsu = PowerSupplies.FirstOrDefault();
    }

    private IEnumerable<CriterionFieldItem> BuildComponentCriteria(string code) => code switch
    {
        "MOT" =>
        [
            CreateCombo("platform", "Платформа", true, false, "--- Intel ---", "Intel", "--- AMD ---", "AMD"),
            CreateCombo("socket", "Сокет", true, false, "--- Intel ---", "LGA775", "LGA1156", "LGA1155", "LGA1150", "LGA1151", "LGA1200", "LGA1700", "LGA1851", "--- AMD ---", "AM2+", "AM3", "AM3+", "FM1", "FM2+", "AM4", "AM5"),
            CreateCombo("chipset", "Чипсет", true, false, "--- Intel ---", "G31", "P35", "P45", "H61", "B75", "Z77", "H81", "B85", "Z97", "H110", "B250", "Z370", "H410", "B460", "H510", "H610", "B660", "Z690", "B760", "Z790", "B860", "Z890", "--- AMD ---", "760G", "970", "990FX", "A320", "B350", "B450", "X470", "B550", "X570", "A620", "B650", "X670", "B850", "X870"),
            CreateCombo("formFactor", "Форм-фактор", true, false, "ATX", "mATX", "Mini-ITX", "E-ATX", "SSI-EEB"),
            CreateCombo("memorySlots", "Слотов ОЗУ", true, false, "1 слот", "2 слота", "4 слота", "6 слотов", "8 слотов"),
            CreateCombo("ddr", "Тип памяти DDR", true, false, "DDR2", "DDR3", "DDR4", "DDR5"),
            CreateCombo("storageIfaces", "Накопители (M.2 / SATA)", true, true, true, "M.2 PCIe 3.0", "M.2 PCIe 4.0", "M.2 PCIe 5.0", "M.2 SATA", "SATA III", "U.2 / NVMe"),
            CreateCombo("pciSlots", "Слоты расширения PCI / PCIe", true, true, true,
                "--- PCI Express ---", "PCIe 5.0 x16", "PCIe 4.0 x16", "PCIe 4.0 x8", "PCIe 4.0 x4", "PCIe 3.0 x16", "PCIe 3.0 x4", "PCIe 3.0 x1", "PCIe 2.0 x1",
                "--- Устаревшие ---", "PCI", "AGP 8x"),
            CreateCombo("network", "Сеть и беспроводная связь", true, false, "1GbE LAN", "2.5GbE LAN", "10GbE LAN", "Wi-Fi 6 / BT", "Wi-Fi 7 / BT"),
            CreateCombo("bios", "Тип BIOS / сигналов ошибок", true, false, "AMI", "Award", "Phoenix", "UEFI AMI", "UEFI CSM"),
            CreateFreeText("customName", "Название (необязательное)")
        ],
        "CPU" =>
        [
            CreateCombo("vendor", "Производитель", true, false, "--- Intel ---", "Intel", "--- AMD ---", "AMD"),
            CreateCombo("architecture", "Архитектура", true, false, "x86_64 (AMD64)", "ARM64 (AArch64)", "x86 (IA-32)", "RISC-V", "PowerPC", "SPARC", "MIPS", "Elbrus / VLIW"),
            CreateCombo("line", "Линейка", true, false, "--- Intel ---", "Core 2", "Nehalem", "Core i3", "Core i5", "Core i7", "Core i9", "Core Ultra 200S", "Xeon", "--- AMD ---", "Athlon", "Phenom II", "FX", "A-Series", "Ryzen 1000", "Ryzen 2000", "Ryzen 3000", "Ryzen 4000", "Ryzen 5000", "Threadripper", "Ryzen 7000", "Ryzen 8000", "Ryzen 9000", "EPYC"),
            CreateCombo("socket", "Сокет", true, false, "--- Intel ---", "LGA775", "LGA1156", "LGA1155", "LGA1150", "LGA1151", "LGA1200", "LGA1700", "LGA1851", "--- AMD ---", "AM2+", "AM3", "AM3+", "FM1", "FM2+", "AM4", "TR4", "AM5"),
            CreateCombo("cores", "Ядра / потоки", true, false, "2/2", "4/4", "4/8", "6/6", "6/12", "8/8", "8/16", "12/20", "16/24", "24/24", "32/64"),
            CreateCombo("chipsets", "Поддерживаемые чипсеты", true, true, false, "--- Intel ---", "G31", "G41", "P35", "P45", "X38", "X48", "H61", "B75", "Z68", "Z77", "H81", "B85", "Z97", "H110", "B150", "Z170", "B250", "Z270", "H310", "B365", "Z390", "H410", "B460", "Z490", "B560", "Z590", "H610", "B660", "Z690", "B760", "Z790", "H810", "B860", "Z890", "--- AMD ---", "770", "790FX", "970", "990FX", "A55", "A75", "A88X", "A320", "B350", "X370", "B450", "X470", "A520", "B550", "X570", "X399", "TRX40", "WRX80", "A620", "B650", "B650E", "X670", "X670E", "B840", "B850", "X870", "X870E"),
            CreateCombo("igpu", "Встроенная графика", true, false, "Есть (iGPU)", "Нет (F-серия)"),
            CreateSlider("clock", "Тактовая частота", 1.6, 6.2, 0.1, 3.6, "ГГц", isDecimal: true),
            CreateSlider("tdp", "Теплопакет (TDP)", 35, 350, 5, 65, "Вт")
        ],
        "GPU" =>
        [
            CreateCombo("chipVendor", "Производитель GPU", true, false, "--- NVIDIA ---", "NVIDIA", "--- AMD ---", "AMD", "--- Intel Arc ---", "Intel Arc"),
            CreateCombo("boardVendor", "Вендор (исполнение)", true, false, "--- Референс ---", "Референс / Founders", "--- NVIDIA ---", "ASUS", "MSI", "Gigabyte", "Palit", "Gainward", "Zotac", "Inno3D", "PNY", "--- AMD ---", "Sapphire", "PowerColor", "XFX", "ASRock", "--- Intel Arc ---", "Limited Edition", "Acer", "Sparkle", "Gunnir"),
            CreateCombo("family", "Семейство / архитектура", true, false, "--- NVIDIA ---", "Tesla", "Fermi", "Kepler", "Maxwell", "Pascal", "Turing", "Ampere", "Ada Lovelace", "Blackwell", "--- AMD ---", "TeraScale 1/2/3", "GCN", "RDNA 1", "RDNA 2", "RDNA 3", "RDNA 4", "--- Intel Arc ---", "Alchemist", "Battlemage"),
            CreateCombo("index", "Поколение и цифровой индекс", true, false, "--- NVIDIA ---", "260", "460", "660", "750", "960", "1050", "1060", "1650", "1660", "2060", "3050", "3060", "3070", "3080", "4060", "4070", "4080", "4090", "5060", "5070", "5080", "5090", "--- AMD ---", "5500", "5600", "5700", "6500", "6600", "6700", "6800", "7600", "7700", "7800", "7900", "9060", "9070", "--- Intel Arc ---", "A310", "A380", "A580", "A750", "A770", "B570", "B580"),
            CreateCombo("tierMod", "Модификация уровня", true, false, "--- NVIDIA ---", "SE", "LE", "GS", "GT", "GTS", "GTX", "RTX", "SUPER", "Ti", "Ti SUPER", "--- AMD ---", "Pro", "XT", "XTX", "X2", "GRE", "Vega", "--- Intel Arc ---", "Limited Edition", "PRO"),
            CreateCombo("pciInterface", "Интерфейс подключения (PCI / PCIe)", true, false,
                "--- PCI Express ---", "PCIe 5.0 x16", "PCIe 5.0 x8", "PCIe 4.0 x16", "PCIe 4.0 x8", "PCIe 4.0 x4", "PCIe 3.0 x16", "PCIe 3.0 x8", "PCIe 3.0 x4", "PCIe 2.0 x16", "PCIe 1.0 x16", "PCIe x1",
                "--- Устаревшие ---", "AGP 8x", "PCI"),
            CreateCombo("vram", "Объём памяти", true, false, "256 МБ", "512 МБ", "1 ГБ", "2 ГБ", "3 ГБ", "4 ГБ", "6 ГБ", "8 ГБ", "10 ГБ", "12 ГБ", "16 ГБ", "20 ГБ", "24 ГБ", "32 ГБ"),
            CreateCombo("vramType", "Тип видеопамяти", true, false, "GDDR5", "GDDR6", "GDDR6X", "GDDR7", "HBM2e"),
            CreateCombo("busWidth", "Разрядность шины", true, false, "64-bit", "128-bit", "192-bit", "256-bit", "384-bit", "512-bit"),
            CreateCombo("ports", "Видеоразъёмы (кол-во в списке)", true, true, true, "HDMI", "HDMI 2.1", "DisplayPort", "DP 2.1", "Mini-DP", "USB-C", "DVI", "VGA"),
            CreateCombo("requiredPsu", "Необходимая мощность БП", true, false, "250 Вт", "300 Вт", "350 Вт", "400 Вт", "450 Вт", "500 Вт", "550 Вт", "600 Вт", "650 Вт", "700 Вт", "750 Вт", "850 Вт", "1000 Вт", "1200 Вт")
        ],
        "RAM" =>
        [
            CreateCombo("brand", "Производитель", true, false, "Kingston", "Samsung", "Corsair", "Crucial", "G.Skill", "ADATA"),
            CreateCombo("line", "Линейка", true, false, "--- Kingston ---", "ValueRAM", "HyperX", "Fury", "Fury Beast", "Fury Renegade", "--- Samsung ---", "Original", "--- Corsair ---", "Vengeance LPX", "Vengeance", "Dominator", "--- Crucial ---", "Ballistix", "Classic", "Pro", "--- G.Skill ---", "Ripjaws", "Trident Z", "Trident Z5"),
            CreateCombo("ddr", "Тип памяти", true, false, "DDR2", "DDR3", "DDR4", "DDR5"),
            CreateCombo("formFactor", "Форм-фактор", true, false, "DIMM (ПК)", "SO-DIMM (ноутбук/неттоп)"),
            CreateCombo("ecc", "Поддержка ECC", true, false, "Non-ECC", "ECC Unbuffered", "ECC Registered"),
            CreateCombo("capacity", "Объём", true, false, "512 МБ", "1 ГБ", "2 ГБ", "4 ГБ", "8 ГБ", "16 ГБ", "32 ГБ", "64 ГБ", "128 ГБ"),
            CreateSlider("freqMin", "Частота от", 667, 8400, 100, 2400, "МГц"),
            CreateSlider("freqMax", "Частота до", 667, 8400, 100, 3200, "МГц")
        ],
        "STO" =>
        [
            CreateCombo("brand", "Производитель", true, false, "Samsung", "Kingston", "WD", "Seagate", "Crucial", "ADATA / XPG"),
            CreateCombo("line", "Линейка / серия", true, false, "--- Samsung ---", "860 EVO", "870 EVO", "970 EVO Plus", "980 PRO", "990 PRO", "--- Kingston ---", "A400", "NV2", "NV3", "KC3000", "Fury Renegade", "--- WD ---", "Blue", "Black", "WD_BLACK SN770", "WD_BLACK SN850X", "--- Seagate ---", "Barracuda", "IronWolf", "FireCuda 530", "--- Crucial ---", "MX500", "P3 Plus", "T500"),
            CreateCombo("type", "Тип", true, false, "SSD", "HDD"),
            CreateCombo("iface", "Форм-фактор и интерфейс", true, false, "3.5\" / 2.5\" SATA III", "2.5\" SATA III", "M.2 SATA", "M.2 NVMe PCIe 3.0 / 4.0", "M.2 NVMe PCIe 4.0", "M.2 NVMe PCIe 4.0 / 5.0", "U.2 / U.3 NVMe"),
            CreateCombo("dramCache", "DRAM-буфер", true, false, "Есть DRAM", "HMB (без DRAM)", "Нет"),
            CreateSlider("capacity", "Объём накопителя", 128, 24576, 128, 512, "ГБ"),
            CreateSlider("speed", "Скорость", 80, 14500, 100, 550, "МБ/с"),
            CreateSlider("tbw", "Ресурс записи (TBW)", 40, 5000, 20, 300, "ТБ")
        ],
        "PSU" =>
        [
            CreateCombo("brand", "Производитель", true, false, "Seasonic", "Corsair", "be quiet!", "Chieftec", "DeepCool", "Cooler Master", "FSP"),
            CreateCombo("series", "Серия / линейка", true, false, "Focus GX", "RMx", "RMe", "Pure Power", "Straight Power", "Hydro K Pro", "MWE Gold"),
            CreateCombo("formFactor", "Форм-фактор", true, false, "ATX", "SFX", "SFX-L", "TFX"),
            CreateCombo("atxStandard", "Стандарт питания", true, false, "ATX 2.x", "ATX 3.0 / PCIe 5.0", "ATX 3.1 / PCIe 5.1", "ATX12VO"),
            CreateCombo("modularity", "Кабели / модульность", true, false, "Немодульный", "Полумодульный", "Полностью модульный"),
            CreateCombo("watts", "Мощность", true, false, "300 Вт", "350 Вт", "450 Вт", "500 Вт", "550 Вт", "600 Вт", "650 Вт", "700 Вт", "750 Вт", "850 Вт", "1000 Вт", "1200 Вт"),
            CreateCombo("cert", "Сертификат", true, false, "Без сертификата", "80+ White", "80+ Bronze", "80+ Gold", "80+ Platinum", "80+ Titanium")
        ],
        "MON" =>
        [
            CreateCombo("brand", "Производитель", true, false, "ASUS", "LG", "Samsung", "Dell", "Acer", "AOC", "MSI", "BenQ", "Philips", "Gigabyte"),
            CreateCombo("series", "Серия", true, false, "ProArt", "ROG Strix", "UltraSharp", "P-Series", "ViewFinity", "PD", "Brilliance"),
            CreateCombo("diag", "Диагональ", true, false, "19\"", "21.5\"", "22\"", "24\"", "27\"", "32\"", "34\"", "38\"", "45\"", "49\""),
            CreateCombo("aspect", "Соотношение сторон", true, false, "4:3", "5:4", "16:9", "16:10", "21:9", "32:9"),
            CreateCombo("res", "Разрешение", true, false, "1280x1024", "1920x1080", "1920x1200", "2560x1440", "3440x1440", "3840x2160"),
            CreateCombo("panel", "Тип матрицы", true, false, "TN", "VA", "IPS", "Fast IPS", "Mini-LED", "QD-OLED", "WOLED"),
            CreateCombo("hz", "Частота обновления", true, false, "60 Гц", "75 Гц", "100 Гц", "120 Гц", "144 Гц", "165 Гц", "180 Гц", "240 Гц"),
            CreateCombo("ergonomics", "Регулировка / крепление", true, false, "Наклон", "Поворот + высота + VESA", "VESA-кронштейн"),
            CreateCombo("ports", "Видеоразъёмы (кол-во в списке)", true, true, true, "VGA", "DVI", "HDMI", "HDMI 2.1", "DisplayPort", "DP 2.1", "Mini-DP", "USB-C", "Thunderbolt"),
            CreateFreeText("customName", "Название (необязательное)")
        ],
        "OS" =>
        [
            CreateCombo("osFamily", "Семейство / Дистрибутив", true, false, "--- Windows ---", "Windows", "--- Linux ---", "Astra Linux", "Ubuntu", "Debian", "RED OS", "Alt Linux", "--- Apple / BSD ---", "macOS", "FreeBSD"),
            CreateCombo("edition", "Редакция / Версия (2007–2025)", true, false, GetAllOsEditions().ToArray()),
            CreateCombo("branch", "Ветка / Редакция", true, false, "Home", "Pro", "Enterprise", "LTSC / LTS", "Server", "Special Edition"),
            CreateCombo("arch", "Разрядность / Архитектура", true, false, "64-bit", "32-bit", "ARM64"),
            CreateCombo("build", "Сборка / Кодовое слово", true, false, GetAllOsBuilds().ToArray()),
            CreateCombo("language", "Язык интерфейса", true, false, "RU", "EN", "Мультиязычный"),
            CreateCombo("license", "Тип лицензии", true, false, "OEM", "Retail (Box/ESD)", "Volume / MAK / KMS", "Корпоративная / ФСТЭК", "Open Source / GPL", "Подписка"),
            CreateFreeText("customName", "Название / редакция выпуска (необязательное)")
        ],
        _ => []
    };

    private (string Display, string Tags) ComposeComponentModel(string code, Func<string, CriterionFieldItem?> find, Func<string, string> get, Func<IEnumerable<string>, string> wrapTags) => code switch
    {
        "MOT" => ComposeBoardModel(find, get, wrapTags),
        "GPU" => ComposeGpuModel(find, get, wrapTags),
        "CPU" => ComposeCpuModel(find, get, wrapTags),
        "RAM" => ComposeRangeModel(get("brand"), get("line"), get("ddr"), get("capacity"), get("freqMin"), get("freqMax"), get("formFactor"), get("ecc"), wrapTags),
        "STO" => (string.Join(", ", new[] { $"{get("brand")} {get("line")}".Trim(), get("type"), get("iface"), get("dramCache"), get("capacity"), get("speed"), get("tbw") == "" ? "" : $"{get("tbw")} TBW" }.Where(s => !string.IsNullOrEmpty(s))),
                  wrapTags([get("brand"), get("line"), get("type"), get("iface"), get("dramCache"), get("capacity"), get("speed"), get("tbw")])),
        "PSU" => (string.Join(", ", new[] { $"{get("brand")} {get("series")}".Trim(), get("formFactor"), get("atxStandard"), get("modularity"), get("watts"), get("cert") }.Where(s => !string.IsNullOrEmpty(s))),
                  wrapTags([get("brand"), get("series"), get("formFactor"), get("atxStandard"), get("modularity"), get("watts"), get("cert")])),
        "MON" => ComposeMonitorModel(find, get, wrapTags),
        "OS" => ComposeOsModel(get, wrapTags),
        _ => (string.Empty, string.Empty)
    };

    private static string[] FormatQuantified(CriterionFieldItem? field)
    {
        var map = field?.GetQuantifiedMap();
        if (map is null || map.Count == 0)
            return [];

        return map
            .Where(kvp => !string.IsNullOrWhiteSpace(kvp.Key) && kvp.Value > 0)
            .Select(kvp => $"{kvp.Key} ×{kvp.Value}")
            .ToArray();
    }

    private static (string, string) ComposeBoardModel(Func<string, CriterionFieldItem?> find, Func<string, string> get, Func<IEnumerable<string>, string> wrapTags)
    {
        var storage = FormatQuantified(find("storageIfaces"));
        var pciSlots = FormatQuantified(find("pciSlots"));
        var head = string.Join(", ", new[]
        {
            get("customName"),
            get("platform"),
            get("socket"),
            get("chipset"),
            get("formFactor"),
            get("memorySlots"),
            get("ddr"),
            pciSlots.Length > 0 ? string.Join(", ", pciSlots) : string.Empty,
            get("network"),
            get("bios"),
            storage.Length > 0 ? string.Join(", ", storage) : string.Empty
        }.Where(s => !string.IsNullOrEmpty(s)));

        var tags = string.Join(" ", new[]
        {
            wrapTags([get("customName"), get("platform"), get("socket"), get("chipset"), get("formFactor"), get("memorySlots"), get("bios"), get("ddr"), get("network")]),
            wrapTags(pciSlots),
            wrapTags(storage)
        }.Where(s => !string.IsNullOrEmpty(s)));
        return (head, tags);
    }

    private static (string, string) ComposeGpuModel(Func<string, CriterionFieldItem?> find, Func<string, string> get, Func<IEnumerable<string>, string> wrapTags)
    {
        var (chip, board, fam, idx, mod, pci, vram, vramType, bus, psu) = (
            get("chipVendor"),
            get("boardVendor"),
            get("family"),
            get("index"),
            get("tierMod"),
            get("pciInterface"),
            get("vram"),
            get("vramType"),
            get("busWidth"),
            get("requiredPsu"));

        var ports = FormatQuantified(find("ports"));
        var main = string.Join(" ", new[]
        {
            string.Join(" ", new[] { chip, board }.Where(s => !string.IsNullOrEmpty(s))),
            string.Join(" ", new[] { idx, mod, fam }.Where(s => !string.IsNullOrEmpty(s)))
        }.Where(s => !string.IsNullOrEmpty(s)));

        var extras = new List<string>();
        if (!string.IsNullOrEmpty(pci)) extras.Add(pci);
        if (!string.IsNullOrEmpty(vram)) extras.Add(string.IsNullOrEmpty(vramType) ? vram : $"{vram} {vramType}");
        if (!string.IsNullOrEmpty(bus)) extras.Add(bus);
        if (ports.Length > 0) extras.Add(string.Join(", ", ports));
        if (!string.IsNullOrEmpty(psu)) extras.Add($"БП {psu}");

        var display = string.Join(", ", new[] { main }.Concat(extras).Where(s => !string.IsNullOrEmpty(s)));
        var tags = string.Join(" ", new[]
        {
            wrapTags([board, chip, idx, mod, fam, pci, vram, vramType, bus, psu == "" ? "" : $"БП {psu}"]),
            wrapTags(ports)
        }.Where(s => !string.IsNullOrEmpty(s)));

        return (display, tags);
    }

    private static (string, string) ComposeCpuModel(Func<string, CriterionFieldItem?> find, Func<string, string> get, Func<IEnumerable<string>, string> wrapTags)
    {
        var (vendor, architecture, line, socket, cores, igpu, clock, tdp) = (
            get("vendor"),
            get("architecture"),
            get("line"),
            get("socket"),
            get("cores"),
            get("igpu"),
            get("clock"),
            get("tdp"));
        var chipsets = GetMultiValues(find("chipsets"));
        var display = string.Join(", ", new[]
        {
            $"{vendor} {line}".Trim(),
            architecture,
            socket,
            cores,
            clock,
            tdp == "" ? "" : $"TDP {tdp}",
            igpu,
            chipsets.Length > 0 ? string.Join(", ", chipsets) : string.Empty
        }.Where(s => !string.IsNullOrEmpty(s)));
        var tags = string.Join(" ", new[]
        {
            wrapTags([vendor, architecture, line, socket, cores, clock, tdp, igpu]),
            wrapTags(chipsets)
        }.Where(s => !string.IsNullOrEmpty(s)));
        return (display, tags);
    }

    private static (string, string) ComposeRangeModel(string brand, string line, string ddr, string cap, string fMin, string fMax, string formFactor, string ecc, Func<IEnumerable<string>, string> wrapTags)
    {
        var freqRange = (fMin != "" && fMax != "") ? $"{fMin}–{fMax}" : fMin + fMax;
        return (string.Join(", ", new[] { $"{brand} {line}".Trim(), ddr, formFactor, ecc, cap, freqRange }.Where(s => !string.IsNullOrEmpty(s))),
                wrapTags([brand, line, ddr, formFactor, ecc, cap, fMin, fMax]));
    }

    private static (string, string) ComposeMonitorModel(Func<string, CriterionFieldItem?> find, Func<string, string> get, Func<IEnumerable<string>, string> wrapTags)
    {
        var ports = FormatQuantified(find("ports"));
        var head = string.Join(" ", new[] { get("brand"), get("series"), get("customName") }.Where(s => !string.IsNullOrEmpty(s)));
        var display = string.Join(", ", new[] { head, get("diag"), get("aspect"), get("res"), get("panel"), get("hz"), get("ergonomics"), ports.Length > 0 ? string.Join(", ", ports) : string.Empty }.Where(s => !string.IsNullOrEmpty(s)));
        var tags = string.Join(" ", new[] { wrapTags([get("brand"), get("series"), get("customName"), get("diag"), get("aspect"), get("res"), get("panel"), get("hz"), get("ergonomics")]), wrapTags(ports) }.Where(s => !string.IsNullOrEmpty(s)));
        return (display, tags);
    }

    private static (string, string) ComposeOsModel(Func<string, string> get, Func<IEnumerable<string>, string> wrapTags)
    {
        var osFamily = get("osFamily");
        var isLinux = osFamily is "Astra Linux" or "Ubuntu" or "Debian" or "RED OS" or "Alt Linux";
        var parts = isLinux
            ? new[] { "Linux", osFamily, get("edition"), get("branch"), get("arch"), get("build"), get("language"), get("license"), get("customName") }
            : new[] { osFamily, get("edition"), get("branch"), get("arch"), get("build"), get("language"), get("license"), get("customName") };
        return (string.Join(" - ", parts.Where(s => !string.IsNullOrEmpty(s))), wrapTags(parts));
    }

    private void SyncOsDependentCriteria()
    {
        var familyField = CriteriaFields.FirstOrDefault(f => f.Key == "osFamily");
        var editionField = CriteriaFields.FirstOrDefault(f => f.Key == "edition");
        var buildField = CriteriaFields.FirstOrDefault(f => f.Key == "build");
        if (familyField is null || editionField is null || buildField is null) return;

        var family = CleanCriterionValue(familyField);
        editionField.ReplaceOptions(string.IsNullOrEmpty(family) ? GetAllOsEditions() : GetOsEditionOptions(family), preserveCurrentIfValid: true);
        var edition = CleanCriterionValue(editionField);
        buildField.ReplaceOptions(string.IsNullOrEmpty(family) ? GetAllOsBuilds() : GetOsBuildOptions(family, edition), preserveCurrentIfValid: true);
    }

    private static IReadOnlyList<string> GetOsEditionOptions(string family) => family switch
    {
        "Windows" => ["--- Клиентские (2007–2025) ---", "Windows Vista", "Windows 7", "Windows 8", "Windows 8.1", "Windows 10", "Windows 11", "--- Серверные (2008–2025) ---", "Windows Server 2008", "Windows Server 2008 R2", "Windows Server 2012", "Windows Server 2012 R2", "Windows Server 2016", "Windows Server 2019", "Windows Server 2022", "Windows Server 2025"],
        "Astra Linux" => ["Special Edition (Смоленск / Воронеж / Орёл x86_64)", "Special Edition (Ленинград / ARM)", "Common Edition (Орёл)"],
        "Ubuntu" => ["18.04 LTS (2018)", "20.04 LTS (2020)", "22.04 LTS (2022)", "24.04 LTS (2024)", "25.04 (2025)", "25.10 (2025)"],
        "Debian" => ["10 (2019)", "11 (2021)", "12 (2023)", "13 (2025)"],
        "RED OS" => ["РЕД ОС 7.3 (2021)", "РЕД ОС 8 (2024)"],
        "Alt Linux" => ["Альт Рабочая станция 8 / 9 / 10 / 11 (2016–2025)", "Альт Сервер 8 / 9 / 10 / 11 (2016–2025)", "Альт СП (ФСТЭК)"],
        "macOS" => ["macOS 13 (2022)", "macOS 14 (2023)", "macOS 15 (2024)", "macOS 26 (2025)"],
        "FreeBSD" => ["12.x (2018)", "13.x (2021)", "14.x (2023–2025)"],
        _ => []
    };

    private static IReadOnlyList<string> GetOsBuildOptions(string family, string edition) => family switch
    {
        "Windows" when edition == "Windows 10" => ["1809 (LTSC 2019)", "21H2 (LTSC 2021)", "22H2 (2022)"],
        "Windows" when edition == "Windows 11" => ["22H2", "23H2 (2023)", "24H2 (LTSC 2024)", "25H2 (2025)"],
        "Astra Linux" => ["1.6 (2018)", "1.7 (2021–2024)", "1.8 (2024–2025)", "2.12 (Орёл)"],
        _ => ["Стандартная сборка", "LTS / Корпоративная", "Актуальный релиз"]
    };

    private static IReadOnlyList<string> GetAllOsEditions() =>
    [
        "--- Windows (2007–2025) ---", "Windows Vista", "Windows 7", "Windows 8", "Windows 8.1", "Windows 10", "Windows 11",
        "Windows Server 2016", "Windows Server 2019", "Windows Server 2022", "Windows Server 2025",
        "--- Linux ---", "Special Edition (Смоленск / Воронеж / Орёл x86_64)", "22.04 LTS (2022)", "24.04 LTS (2024)", "12 (2023)", "13 (2025)",
        "РЕД ОС 7.3 (2021)", "РЕД ОС 8 (2024)", "Альт Рабочая станция 8 / 9 / 10 / 11 (2016–2025)",
        "--- macOS / FreeBSD ---", "macOS 14 (2023)", "macOS 15 (2024)", "macOS 26 (2025)", "14.x (2023–2025)"
    ];

    private static IReadOnlyList<string> GetAllOsBuilds() =>
    [
        "--- Windows ---", "SP1 (7601)", "1809 (LTSC 2019)", "21H2 (LTSC 2021)", "22H2 (2022)", "23H2 (2023)", "24H2 (LTSC 2024)", "25H2 (2025)",
        "--- Linux / BSD ---", "1.7 (2021–2024)", "1.8 (2024–2025)", "2.12 (Орёл)", "Noble Numbat (24.04 LTS)", "Bookworm (12)", "Trixie (13)"
    ];
}