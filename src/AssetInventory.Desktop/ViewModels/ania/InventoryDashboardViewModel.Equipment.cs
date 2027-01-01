using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using AssetInventory.Desktop.Models;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;

namespace AssetInventory.Desktop.ViewModels;

public sealed class EquipmentFaultHistoryItem
{
    public string Date { get; init; } = string.Empty;
    public string Source { get; init; } = "Ручная";
    public string Description { get; init; } = string.Empty;
    public string Status { get; init; } = "Закрыта";
}

public sealed class EquipmentModelSubgroup : ViewModelBase
{
    private bool _isExpanded = true;
    public string ModelName { get; init; } = string.Empty;
    public ObservableCollection<EquipmentUnitDetail> Units { get; } = [];
    public string HeaderTitle => ModelName;
    public string CountLabel => $"Единиц: {Units.Count}";
    public bool IsExpanded { get => _isExpanded; set => SetProperty(ref _isExpanded, value); }
    public void Refresh() => OnPropertyChanged(nameof(CountLabel));

    public void SortUnitsWriteOffLast()
    {
        var ordered = Units
            .OrderBy(u => u.IsWriteOffApproved ? 1 : 0)
            .ThenBy(u => u.IsPendingWriteOff ? 1 : 0)
            .ThenBy(u => u.InventoryNumber, StringComparer.Ordinal)
            .ToList();

        for (var targetIndex = 0; targetIndex < ordered.Count; targetIndex++)
        {
            var item = ordered[targetIndex];
            var currentIndex = Units.IndexOf(item);
            if (currentIndex >= 0 && currentIndex != targetIndex)
                Units.Move(currentIndex, targetIndex);
        }
    }
}

public sealed class EquipmentUnitDetail : ViewModelBase
{
    private readonly Action? _onChanged;
    private readonly Action<EquipmentUnitDetail>? _onWriteOffApproved;
    private string _state = "Рабочая", _repairLocation = "—", _repairLocationSelection = "На заводе", _serviceCenterName = string.Empty, _faultDescription = "—";
    private string _repairWorkflowSelection = "В ремонте", _detectedProblemSelection = "Подтверждена", _customDetectedProblem = string.Empty;
    private string _assignedPerson = "—", _department = string.Empty, _building = "Склад", _room = "—";
    private string _componentsSummary = string.Empty;
    private bool _createdFromTicket, _suppressLocationRule;
    private bool _isSelected;
    private bool _isHistoryExpanded;
    private double _deleteHoldProgress;
    private bool _isPendingWriteOff;
    private bool _isWriteOffApproved;
    private Dictionary<string, string> _componentCriteria = new(StringComparer.OrdinalIgnoreCase);

    public EquipmentUnitDetail(Action? onChanged = null, Action<EquipmentUnitDetail>? onWriteOffApproved = null)
    {
        _onChanged = onChanged;
        _onWriteOffApproved = onWriteOffApproved;
    }

    public string InventoryNumber { get; init; } = string.Empty;
    public string SerialNumber { get; init; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string GroupCode { get; init; } = string.Empty;

    public Dictionary<string, string> ComponentCriteria
    {
        get => _componentCriteria;
        set => _componentCriteria = value is null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(value, StringComparer.OrdinalIgnoreCase);
    }

    public List<ComponentUnitItem> BoundComponentUnits { get; } = [];

    public string ComponentsSummary
    {
        get => _componentsSummary;
        set
        {
            if (!SetProperty(ref _componentsSummary, value ?? string.Empty)) return;
            OnPropertyChanged(nameof(HasComponentsSummary));
        }
    }

    public bool HasComponentsSummary => !string.IsNullOrWhiteSpace(_componentsSummary);

    public IReadOnlyList<string> DetectedProblemOptions { get; init; } = [];

    public IReadOnlyList<string> BuildingOptions { get; init; } = ["—", "Склад", "Корпус №1"];
    public IReadOnlyList<string> RoomOptions { get; init; } = ["—", "Каб. 201", "Каб. 202"];
    public IReadOnlyList<string> EmployeeOptions { get; init; } = ["—"];

    public ObservableCollection<EquipmentFaultHistoryItem> FaultHistory { get; } = [];
    public bool IsHistoryExpanded { get => _isHistoryExpanded; set => SetProperty(ref _isHistoryExpanded, value); }
    public string FaultHistorySummary => FaultHistory.Count == 0
        ? "История поломок: нет записей"
        : $"История поломок: {FaultHistory.Count}";

    public void AddFaultHistory(string description, string source = "Ручная", string status = "Закрыта")
    {
        if (string.IsNullOrWhiteSpace(description) || description == "—") return;
        FaultHistory.Insert(0, new EquipmentFaultHistoryItem
        {
            Date = DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
            Source = source,
            Description = description.Trim(),
            Status = status
        });
        OnPropertyChanged(nameof(FaultHistorySummary));
    }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (!SetProperty(ref _isSelected, value)) return;
            if (!value) DeleteHoldProgress = 0;
            NotifyVisualState();
        }
    }

    public double DeleteHoldProgress { get => _deleteHoldProgress; set => SetProperty(ref _deleteHoldProgress, Math.Clamp(value, 0, 1)); }

    public bool IsPendingWriteOff
    {
        get => _isPendingWriteOff;
        set
        {
            if (!SetProperty(ref _isPendingWriteOff, value)) return;
            NotifyVisualState();
            OnPropertyChanged(nameof(WriteOffBadge));
        }
    }

    public bool IsWriteOffApproved
    {
        get => _isWriteOffApproved;
        set
        {
            if (!SetProperty(ref _isWriteOffApproved, value)) return;
            NotifyVisualState();
            OnPropertyChanged(nameof(WriteOffBadge));
            OnPropertyChanged(nameof(CanEditRoom));
            OnPropertyChanged(nameof(CanEditEmployee));
            if (value)
                _onWriteOffApproved?.Invoke(this);
        }
    }

    private void NotifyVisualState()
    {
        OnPropertyChanged(nameof(RowStatusBrush));
        OnPropertyChanged(nameof(RowBorderBrush));
        OnPropertyChanged(nameof(RowBorderThickness));
        OnPropertyChanged(nameof(RowBoxShadow));
        OnPropertyChanged(nameof(RowOpacity));
        OnPropertyChanged(nameof(StatusBadgeBrush));
    }

    public string RowStatusBrush =>
        IsWriteOffApproved ? "#EEF1F5" :
        IsPendingWriteOff ? "#FFF9EE" :
        IsSelected ? "#FFF9EE" : "#FFFFFF";

    public string RowBorderBrush =>
        IsWriteOffApproved ? "#CBD5E1" :
        IsPendingWriteOff ? "#E6B96A" :
        IsSelected ? "#E6B96A" : "#E4EAF3";

    public string RowBorderThickness =>
        (IsWriteOffApproved || IsPendingWriteOff || IsSelected) ? "1.5" : "1";

    public string RowBoxShadow =>
        (IsWriteOffApproved || IsPendingWriteOff || IsSelected)
            ? "0 8 22 -8 #38B45309"
            : "0 2 6 -4 #120F172A";

    public double RowOpacity => 1.0;

    public string StatusBadgeBrush =>
        IsWriteOffApproved ? "#E2E8F0" :
        IsPendingWriteOff ? "#FEF3C7" : "#F4F7FB";

    public string WriteOffBadge => IsWriteOffApproved ? "Списано (одобрено)" : IsPendingWriteOff ? "На списании (20 сек...)" : string.Empty;

    public bool CreatedFromTicket { get => _createdFromTicket; set { if (SetProperty(ref _createdFromTicket, value)) OnPropertyChanged(nameof(TicketBadgeLabel)); } }
    public string TicketBadgeLabel => CreatedFromTicket ? "Из тикета" : "Ручная";
    public bool IsFaultOrTicketActive => CreatedFromTicket || State != "Рабочая";

    public string Building
    {
        get => _building;
        set
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();
            if (!SetProperty(ref _building, normalized)) return;

            if (_suppressLocationRule) return;
            _suppressLocationRule = true;
            try
            {
                if (normalized is "—" or "Склад")
                {
                    _building = "Склад";
                    _room = "—";
                    _department = "Склад";
                    _assignedPerson = "—";
                    OnPropertyChanged(nameof(Building));
                    OnPropertyChanged(nameof(Room));
                    OnPropertyChanged(nameof(AssignedPerson));
                }
                else if (_department == "Склад")
                {
                    _department = string.Empty;
                }
            }
            finally { _suppressLocationRule = false; }

            OnPropertyChanged(nameof(CanEditRoom));
            OnPropertyChanged(nameof(CanEditEmployee));
            OnPropertyChanged(nameof(AssignedTo));
            _onChanged?.Invoke();
        }
    }

    public bool CanEditRoom => !IsWriteOffApproved && !string.IsNullOrWhiteSpace(_building) && _building is not "—" and not "Склад";
    public bool CanEditEmployee => CanEditRoom && !string.IsNullOrWhiteSpace(_room) && _room != "—";

    public string Room
    {
        get => _room;
        set
        {
            var normalized = !CanEditRoom || string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();
            if (!SetProperty(ref _room, normalized)) return;
            if (normalized == "—")
            {
                _assignedPerson = "—";
                OnPropertyChanged(nameof(AssignedPerson));
            }
            OnPropertyChanged(nameof(CanEditEmployee));
            OnPropertyChanged(nameof(AssignedTo));
            _onChanged?.Invoke();
        }
    }

    public string AssignedPerson
    {
        get => _assignedPerson;
        set
        {
            var normalized = !CanEditEmployee || string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();
            if (!SetProperty(ref _assignedPerson, normalized)) return;
            OnPropertyChanged(nameof(AssignedTo));
            _onChanged?.Invoke();
        }
    }

    public string Department { get => _department; set => SetProperty(ref _department, value); }

    public void SetInitialPlacement(string? building, string? room, string? employee, string? department)
    {
        _suppressLocationRule = true;
        try
        {
            var cleanBuilding = string.IsNullOrWhiteSpace(building) ? "—" : building.Trim();
            var cleanRoom = string.IsNullOrWhiteSpace(room) ? "—" : room.Trim();

            if (cleanBuilding is "—" or "Склад")
            {
                _building = "Склад";
                _room = "—";
                _department = "Склад";
                _assignedPerson = "—";
            }
            else
            {
                _building = cleanBuilding;
                _room = cleanRoom;
                _department = department ?? string.Empty;
                _assignedPerson = cleanRoom == "—" || string.IsNullOrWhiteSpace(employee) ? "—" : employee.Trim();
            }
        }
        finally { _suppressLocationRule = false; }

        OnPropertyChanged(nameof(Building));
        OnPropertyChanged(nameof(Room));
        OnPropertyChanged(nameof(CanEditRoom));
        OnPropertyChanged(nameof(CanEditEmployee));
        OnPropertyChanged(nameof(AssignedPerson));
        OnPropertyChanged(nameof(Department));
        OnPropertyChanged(nameof(AssignedTo));
    }

    public string State
    {
        get => _state;
        set
        {
            if (!SetProperty(ref _state, value)) return;
            if (value == "Рабочая")
            {
                _createdFromTicket = false; _repairLocation = "—"; _faultDescription = "—"; _serviceCenterName = string.Empty; _customDetectedProblem = string.Empty;
                OnPropertyChanged(nameof(TicketBadgeLabel)); OnPropertyChanged(nameof(RepairLocationLabel)); OnPropertyChanged(nameof(FaultLabel));
                OnPropertyChanged(nameof(IsServiceCenterInputVisible)); OnPropertyChanged(nameof(IsCustomProblemVisible));
            }
            else if (_repairLocation == "—") { _repairLocation = _repairLocationSelection; OnPropertyChanged(nameof(RepairLocationLabel)); }
            OnPropertyChanged(nameof(IsFaultOrTicketActive));
        }
    }

    public string RepairLocationSelection { get => _repairLocationSelection; set { if (!SetProperty(ref _repairLocationSelection, value)) return; if (IsFaultOrTicketActive) _repairLocation = value; OnPropertyChanged(nameof(RepairLocationLabel)); OnPropertyChanged(nameof(IsServiceCenterInputVisible)); } }
    public string ServiceCenterName { get => _serviceCenterName; set { if (SetProperty(ref _serviceCenterName, value)) OnPropertyChanged(nameof(RepairLocationLabel)); } }
    public bool IsServiceCenterInputVisible => IsFaultOrTicketActive && _repairLocationSelection == "В сервисном центре";
    public string FaultDescription { get => _faultDescription; set { if (SetProperty(ref _faultDescription, value)) OnPropertyChanged(nameof(FaultLabel)); } }
    public string RepairWorkflowSelection { get => _repairWorkflowSelection; set { if (!SetProperty(ref _repairWorkflowSelection, value)) return; State = value == "Решена на месте" ? "Рабочая" : value == "Сломана" ? "Сломана" : "В ремонте"; } }
    public string DetectedProblemSelection { get => _detectedProblemSelection; set { if (!SetProperty(ref _detectedProblemSelection, value)) return; OnPropertyChanged(nameof(IsCustomProblemVisible)); } }
    public bool IsCustomProblemVisible => IsFaultOrTicketActive && _detectedProblemSelection == "Другое";
    public string CustomDetectedProblem { get => _customDetectedProblem; set => SetProperty(ref _customDetectedProblem, value); }
    public string AssignedTo => $"{AssignedPerson} · {Building} · {Room}";
    public string FaultLabel => !IsFaultOrTicketActive || State == "Рабочая" ? "—" : FaultDescription;
    public string RepairLocationLabel => !IsFaultOrTicketActive || State == "Рабочая" ? "—" : string.IsNullOrWhiteSpace(ServiceCenterName) ? _repairLocation : $"{_repairLocation} ({ServiceCenterName.Trim()})";
}

public sealed class EquipmentGroupRow : ViewModelBase
{
    private bool _isExpanded;
    public string Code { get; init; } = string.Empty;
    public int InventoryDigit { get; init; }
    public string TypeName { get; init; } = string.Empty;
    public bool IsPersonalDevice => Code is "MON" or "PC" or "MOU" or "KEY";
    public bool IsPcAssembly => Code == "PC";
    public bool IsRoomDevice => Code is "PRN-LAS" or "MFP" or "SCN" or "PLT";
    public ObservableCollection<string> Models { get; } = [];
    public ObservableCollection<EquipmentUnitDetail> Units { get; } = [];
    public ObservableCollection<EquipmentModelSubgroup> ModelSubgroups { get; } = [];
    public string TemplateName => $"{InventoryDigit} · {Code} — {TypeName}";
    public int TotalCount => Units.Count;
    public int WorkingCount => Units.Count(u => u.State == "Рабочая");
    public int BrokenOrRepairCount => Units.Count(u => u.State != "Рабочая");
    public string SummaryLine => $"Всего: {TotalCount} · Рабочих: {WorkingCount} · Ремонт/сбой: {BrokenOrRepairCount}";
    public bool IsExpanded { get => _isExpanded; set => SetProperty(ref _isExpanded, value); }

    public void RebuildModelSubgroups()
    {
        var expandedByModel = ModelSubgroups.ToDictionary(s => s.ModelName, s => s.IsExpanded);
        ModelSubgroups.Clear();

        foreach (var grp in Units.GroupBy(u => string.IsNullOrWhiteSpace(u.ModelName) ? "Без модели" : u.ModelName))
        {
            var sub = new EquipmentModelSubgroup
            {
                ModelName = grp.Key,
                IsExpanded = expandedByModel.TryGetValue(grp.Key, out var wasExp) ? wasExp : true
            };
            foreach (var u in grp) sub.Units.Add(u);
            sub.SortUnitsWriteOffLast();
            ModelSubgroups.Add(sub);
        }

        RefreshCounts();
    }

    public void MoveUnitToBottomIfWriteOffApproved(EquipmentUnitDetail unit)
    {
        if (!unit.IsWriteOffApproved)
            return;

        var groupIndex = Units.IndexOf(unit);
        if (groupIndex >= 0 && groupIndex < Units.Count - 1)
        {
            Units.RemoveAt(groupIndex);
            Units.Add(unit);
        }

        foreach (var sub in ModelSubgroups)
        {
            if (sub.Units.Contains(unit))
                sub.SortUnitsWriteOffLast();
        }
    }

    public void RefreshCounts()
    {
        foreach (var sub in ModelSubgroups)
        {
            sub.SortUnitsWriteOffLast();
            sub.Refresh();
        }
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(WorkingCount));
        OnPropertyChanged(nameof(BrokenOrRepairCount));
        OnPropertyChanged(nameof(SummaryLine));
    }
}

public sealed class SupportTicketRecord
{
    public string TicketId { get; init; } = string.Empty;
    public string CreatedAt { get; init; } = string.Empty;
    public string AuthorSummary { get; init; } = string.Empty;
    public string DeviceSummary { get; init; } = string.Empty;
    public string SymptomChain { get; init; } = string.Empty;
    public string DiagnosedFault { get; init; } = string.Empty;
    public string ReviewStatus { get; init; } = string.Empty;
}

public partial class InventoryDashboardViewModel
{
    private EquipmentGroupRow? _selectedEquipmentGroup;
    private string? _selectedEquipmentModel;
    private string _unitInventoryNumber = "11000001", _unitSerialNumber = string.Empty;
    private EmployeeRecord? _selectedEmployee;
    private bool _assignToWarehouse;
    private LocationRecord? _selectedLocation;
    private string? _newUnitBuilding = "—";
    private string? _newUnitRoom = "—";
    private bool _suppressDraftLocationRule;
    private string _equipmentStatusMessage = "Выберите тип техники и модель.";

    private EquipmentUnitDetail? _selectedEquipmentUnit;
    private bool _isWriteOffOverlayOpen;
    private string _writeOffStep = "Warning";
    private string _writeOffPassword = string.Empty;
    private string _writeOffPasswordError = string.Empty;

    private bool _isReplaceOverlayOpen;
    private string _replacePassword = string.Empty;
    private string _replacePasswordError = string.Empty;
    private string _replaceCompatibilityError = string.Empty;
    private ComponentUnitItem? _selectedReplacementCandidateUnit;
    private EquipmentUnitDetail? _replacementTargetEquipment;

    private string _memoCompany = "ООО «Allaranto»";
    private string _memoDirector = string.Empty;
    private string _memoDepartment = string.Empty;
    private string _memoAuthor = string.Empty;
    private string _memoReason = string.Empty;
    private string _memoDeviceName = string.Empty;
    private string _memoInventoryNumber = string.Empty;
    private string _memoManufactureYear = "2025";
    private string _memoReplacementAction = "Взять со склада";
    private string _memoReplacementInventory = string.Empty;
    private string _memoDate = DateTime.Now.ToString("dd.MM.yyyy");

    private EmployeeRecord? _selectedTicketEmployee;
    private string _ticketDeviceType = "Принтеры", _ticketTargetInventory = string.Empty, _ticketSymptom = "Общая неисправность";
    private string? _ticketDetailOption = "Требуется диагностика инженера";
    private string _ticketReviewStatus = "В ремонте", _ticketServiceCenterName = string.Empty, _ticketPreviewRepairPlace = "На заводе";
    private string _ticketStatusMessage = "Выберите сотрудника из БД.";

    private ComponentUnitItem? _selectedAssemblyBoardUnit;
    private ComponentUnitItem? _selectedAssemblyCpuUnit;
    private ComponentUnitItem? _selectedAssemblyRamUnit;
    private ComponentUnitItem? _selectedAssemblyStorageUnit;
    private ComponentUnitItem? _selectedAssemblyGpuUnit;
    private ComponentUnitItem? _selectedAssemblyMonitorUnit;
    private ComponentUnitItem? _selectedAssemblyPsuUnit;
    private ComponentUnitItem? _selectedAssemblyOsUnit;
    private ComponentUnitItem? _selectedAssemblyMouseUnit;
    private ComponentUnitItem? _selectedAssemblyKeyboardUnit;

    public ObservableCollection<ComponentUnitItem> AvailableBoardUnits { get; } = [];
    public ObservableCollection<ComponentUnitItem> AvailableCpuUnits { get; } = [];
    public ObservableCollection<ComponentUnitItem> AvailableRamUnits { get; } = [];
    public ObservableCollection<ComponentUnitItem> AvailableStorageUnits { get; } = [];
    public ObservableCollection<ComponentUnitItem> AvailableGpuUnits { get; } = [];
    public ObservableCollection<ComponentUnitItem> AvailableMonitorUnits { get; } = [];
    public ObservableCollection<ComponentUnitItem> AvailablePsuUnits { get; } = [];
    public ObservableCollection<ComponentUnitItem> AvailableOsUnits { get; } = [];
    public ObservableCollection<ComponentUnitItem> AvailableMouseUnits { get; } = [];
    public ObservableCollection<ComponentUnitItem> AvailableKeyboardUnits { get; } = [];
    public ObservableCollection<ComponentUnitItem> ReplacementCandidateUnits { get; } = [];

    public ComponentUnitItem? SelectedAssemblyBoardUnit { get => _selectedAssemblyBoardUnit; set => SetProperty(ref _selectedAssemblyBoardUnit, value); }
    public ComponentUnitItem? SelectedAssemblyCpuUnit { get => _selectedAssemblyCpuUnit; set => SetProperty(ref _selectedAssemblyCpuUnit, value); }
    public ComponentUnitItem? SelectedAssemblyRamUnit { get => _selectedAssemblyRamUnit; set => SetProperty(ref _selectedAssemblyRamUnit, value); }
    public ComponentUnitItem? SelectedAssemblyStorageUnit { get => _selectedAssemblyStorageUnit; set => SetProperty(ref _selectedAssemblyStorageUnit, value); }
    public ComponentUnitItem? SelectedAssemblyGpuUnit { get => _selectedAssemblyGpuUnit; set => SetProperty(ref _selectedAssemblyGpuUnit, value); }
    public ComponentUnitItem? SelectedAssemblyMonitorUnit { get => _selectedAssemblyMonitorUnit; set => SetProperty(ref _selectedAssemblyMonitorUnit, value); }
    public ComponentUnitItem? SelectedAssemblyPsuUnit { get => _selectedAssemblyPsuUnit; set => SetProperty(ref _selectedAssemblyPsuUnit, value); }
    public ComponentUnitItem? SelectedAssemblyOsUnit { get => _selectedAssemblyOsUnit; set => SetProperty(ref _selectedAssemblyOsUnit, value); }
    public ComponentUnitItem? SelectedAssemblyMouseUnit { get => _selectedAssemblyMouseUnit; set => SetProperty(ref _selectedAssemblyMouseUnit, value); }
    public ComponentUnitItem? SelectedAssemblyKeyboardUnit { get => _selectedAssemblyKeyboardUnit; set => SetProperty(ref _selectedAssemblyKeyboardUnit, value); }

    public bool IsReplaceOverlayOpen { get => _isReplaceOverlayOpen; set => SetProperty(ref _isReplaceOverlayOpen, value); }
    public string ReplacePassword { get => _replacePassword; set => SetProperty(ref _replacePassword, value); }
    public string ReplacePasswordError { get => _replacePasswordError; set => SetProperty(ref _replacePasswordError, value); }
    public string ReplaceCompatibilityError { get => _replaceCompatibilityError; set => SetProperty(ref _replaceCompatibilityError, value); }
    public ComponentUnitItem? SelectedReplacementCandidateUnit { get => _selectedReplacementCandidateUnit; set => SetProperty(ref _selectedReplacementCandidateUnit, value); }

    public ObservableCollection<string> RepairLocationOptions { get; } = ["На заводе", "В сервисном центре"];
    public ObservableCollection<string> RepairWorkflowOptions { get; } = ["Сломана", "В ремонте", "Решена на месте"];
    public ObservableCollection<string> WriteOffReplacementOptions { get; } = ["Взять со склада", "Закупить"];
    public ObservableCollection<string> TicketDeviceTypes { get; } = ["Принтеры", "МФУ", "Сканеры", "Плоттеры", "Мониторы", "Компьютеры", "Мыши", "Клавиатура"];
    public ObservableCollection<EquipmentGroupRow> EquipmentGroups { get; } = [];
    public ObservableCollection<string> BuildingOptions { get; } = ["—", "Склад", "Корпус №1"];
    public ObservableCollection<string> RoomOptions { get; } = ["—", "Каб. 201", "Каб. 202"];
    public ObservableCollection<string> EmployeeNameOptions { get; } = ["—"];
    public ObservableCollection<string> TicketTargetInventories { get; } = [];
    public ObservableCollection<string> TicketSymptomOptions { get; } = ["Общая неисправность", "Полосит при печати", "Не включается", "BSOD"];
    public ObservableCollection<string> TicketDetailOptions { get; } = ["Требуется диагностика инженера", "Замятие / ролик", "Сигнал BIOS"];
    public ObservableCollection<SupportTicketRecord> SubmittedTickets { get; } = [];

    private IEnumerable<ComponentUnitItem> FindFreeUnits(string code, string? displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return [];

        var compGroup = TemplateGroups.FirstOrDefault(g => g.CategoryName == "Комплектующее");
        var template = compGroup?.Templates.FirstOrDefault(t => string.Equals(t.Code, code, StringComparison.OrdinalIgnoreCase));
        if (template is null) return [];

        var matchedModels = template.ModelEntries
            .Where(m => string.Equals(m.Title, displayName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(m.ModelName, displayName, StringComparison.OrdinalIgnoreCase) ||
                        displayName.Contains(m.ModelName, StringComparison.OrdinalIgnoreCase) ||
                        m.ModelName.Contains(displayName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return matchedModels
            .SelectMany(m => m.PhysicalUnits)
            .Where(u => u.IsFree);
    }

    private void SyncPicker(ObservableCollection<ComponentUnitItem> target, string code, string? selectedDisplayName, Action<ComponentUnitItem?> setter)
    {
        var prev = target.FirstOrDefault();
        target.Clear();
        if (string.IsNullOrWhiteSpace(selectedDisplayName))
        {
            setter(null);
            return;
        }

        foreach (var freeUnit in FindFreeUnits(code, selectedDisplayName))
            target.Add(freeUnit);

        var next = (prev is not null && target.Contains(prev)) ? prev : target.FirstOrDefault();
        setter(next);
    }

    private void SyncSlotUnits(AssemblySlotItem slot, string code, string? selectedDisplayName, HashSet<string> usedInventories)
    {
        var prev = slot.SelectedUnit;
        slot.AvailableUnits.Clear();

        if (string.IsNullOrWhiteSpace(selectedDisplayName))
        {
            slot.SetSelectedUnitSilent(null);
            return;
        }

        var candidates = FindFreeUnits(code, selectedDisplayName)
            .Where(u => !usedInventories.Contains(u.InventoryNumber))
            .ToList();

        foreach (var freeUnit in candidates)
            slot.AvailableUnits.Add(freeUnit);

        var next = (prev is not null && candidates.Contains(prev))
            ? prev
            : candidates.FirstOrDefault();

        slot.SetSelectedUnitSilent(next);
        if (next is not null)
            usedInventories.Add(next.InventoryNumber);
    }

    private void SyncPortMonitorUnits(GpuPortMonitorSlotItem portSlot, HashSet<string> usedInventories)
    {
        var prev = portSlot.SelectedUnit;
        portSlot.AvailableUnits.Clear();

        if (portSlot.SelectedMonitor is null || string.IsNullOrWhiteSpace(portSlot.SelectedMonitor.DisplayName))
        {
            portSlot.SetSelectedUnitSilent(null);
            return;
        }

        var candidates = FindFreeUnits("MON", portSlot.SelectedMonitor.DisplayName)
            .Where(u => !usedInventories.Contains(u.InventoryNumber))
            .ToList();

        foreach (var freeUnit in candidates)
            portSlot.AvailableUnits.Add(freeUnit);

        var next = (prev is not null && candidates.Contains(prev))
            ? prev
            : candidates.FirstOrDefault();

        portSlot.SetSelectedUnitSilent(next);
        if (next is not null)
            usedInventories.Add(next.InventoryNumber);
    }

    public void RefreshAllComponentUnitPickers()
    {
        if (_isSyncingUnitPickers) return;
        _isSyncingUnitPickers = true;
        try
        {
            SyncPicker(AvailableBoardUnits, "MOT", AssemblyBoard?.DisplayName, u => SelectedAssemblyBoardUnit = u);
            SyncPicker(AvailableCpuUnits, "CPU", AssemblyCpu?.DisplayName, u => SelectedAssemblyCpuUnit = u);
            SyncPicker(AvailableRamUnits, "RAM", AssemblyRam?.DisplayName, u => SelectedAssemblyRamUnit = u);
            SyncPicker(AvailableStorageUnits, "STO", AssemblyStorage?.DisplayName, u => SelectedAssemblyStorageUnit = u);
            SyncPicker(AvailableGpuUnits, "GPU", AssemblyGpu?.DisplayName, u => SelectedAssemblyGpuUnit = u);
            SyncPicker(AvailableMonitorUnits, "MON", AssemblyMonitor?.DisplayName, u => SelectedAssemblyMonitorUnit = u);
            SyncPicker(AvailablePsuUnits, "PSU", AssemblyPsu?.DisplayName, u => SelectedAssemblyPsuUnit = u);
            SyncPicker(AvailableOsUnits, "OS", AssemblyOs?.DisplayName, u => SelectedAssemblyOsUnit = u);
            SyncPicker(AvailableMouseUnits, "MOU", AssemblyMouse?.DisplayName, u => SelectedAssemblyMouseUnit = u);
            SyncPicker(AvailableKeyboardUnits, "KEY", AssemblyKeyboard?.DisplayName, u => SelectedAssemblyKeyboardUnit = u);

            var usedRam = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var slot in AssemblyRamSlots)
                SyncSlotUnits(slot, "RAM", slot.SelectedComponent?.DisplayName, usedRam);

            var usedStorage = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var slot in AssemblyStorageSlots)
                SyncSlotUnits(slot, "STO", slot.SelectedComponent?.DisplayName, usedStorage);

            var usedGpu = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var slot in AssemblyGpuSlots)
                SyncSlotUnits(slot, "GPU", slot.SelectedComponent?.DisplayName, usedGpu);

            var usedMonitor = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var portSlot in AssemblyGpuPortSlots)
                SyncPortMonitorUnits(portSlot, usedMonitor);
        }
        finally
        {
            _isSyncingUnitPickers = false;
        }
    }

    private void BindUnitToPc(ComponentUnitItem? componentUnit, string pcInventoryNumber, EquipmentUnitDetail ownerUnit)
    {
        if (componentUnit is null || !componentUnit.IsFree) return;
        componentUnit.AssignedPcInventory = pcInventoryNumber;
        ownerUnit.BoundComponentUnits.Add(componentUnit);
        var compGroup = TemplateGroups.FirstOrDefault(g => g.CategoryName == "Комплектующее");
        var model = compGroup?.Templates.SelectMany(t => t.ModelEntries).FirstOrDefault(m => m.PhysicalUnits.Contains(componentUnit));
        model?.RefreshUnitStats();
    }

    public EquipmentGroupRow? SelectedEquipmentGroup
    {
        get => _selectedEquipmentGroup;
        set
        {
            if (!SetProperty(ref _selectedEquipmentGroup, value)) return;
            OnPropertyChanged(nameof(IsPersonalSelection));
            OnPropertyChanged(nameof(IsPcAssemblySelection));
            OnPropertyChanged(nameof(IsRoomSelection));
            OnPropertyChanged(nameof(IsModelRequired));
            SyncCategoryModelsIntoGroup(value);
            if (value?.IsPcAssembly == true)
            {
                RefreshPcAssemblyCatalogFromDocuments();
                RefreshAllComponentUnitPickers();
            }
            SelectedEquipmentModel = value?.Models.FirstOrDefault();
            UpdateAutoInventoryNumber();
        }
    }

    public EquipmentUnitDetail? SelectedEquipmentUnit
    {
        get => _selectedEquipmentUnit;
        set
        {
            if (ReferenceEquals(_selectedEquipmentUnit, value)) return;
            if (_selectedEquipmentUnit is not null) _selectedEquipmentUnit.IsSelected = false;
            SetProperty(ref _selectedEquipmentUnit, value);
            if (_selectedEquipmentUnit is not null) _selectedEquipmentUnit.IsSelected = true;
        }
    }

    public bool IsWriteOffOverlayOpen { get => _isWriteOffOverlayOpen; set => SetProperty(ref _isWriteOffOverlayOpen, value); }
    public bool IsWriteOffWarningStep => _writeOffStep == "Warning";
    public bool IsWriteOffPasswordStep => _writeOffStep == "Password";
    public bool IsWriteOffMemoStep => _writeOffStep == "Memo";

    public string WriteOffPassword { get => _writeOffPassword; set => SetProperty(ref _writeOffPassword, value); }
    public string WriteOffPasswordError { get => _writeOffPasswordError; set => SetProperty(ref _writeOffPasswordError, value); }

    public string MemoCompany { get => _memoCompany; set => SetProperty(ref _memoCompany, value); }
    public string MemoDirector { get => _memoDirector; set => SetProperty(ref _memoDirector, value); }
    public string MemoDepartment { get => _memoDepartment; set => SetProperty(ref _memoDepartment, value); }
    public string MemoAuthor { get => _memoAuthor; set => SetProperty(ref _memoAuthor, value); }
    public string MemoReason { get => _memoReason; set => SetProperty(ref _memoReason, value); }
    public string MemoDeviceName { get => _memoDeviceName; set => SetProperty(ref _memoDeviceName, value); }
    public string MemoInventoryNumber { get => _memoInventoryNumber; set => SetProperty(ref _memoInventoryNumber, value); }
    public string MemoManufactureYear { get => _memoManufactureYear; set => SetProperty(ref _memoManufactureYear, value); }
    public string MemoReplacementAction { get => _memoReplacementAction; set => SetProperty(ref _memoReplacementAction, value); }
    public string MemoReplacementInventory { get => _memoReplacementInventory; set => SetProperty(ref _memoReplacementInventory, value); }
    public string MemoDate { get => _memoDate; set => SetProperty(ref _memoDate, value); }

    public bool IsPersonalSelection => SelectedEquipmentGroup?.IsPersonalDevice == true;
    public bool IsPcAssemblySelection => SelectedEquipmentGroup?.IsPcAssembly == true;
    public bool IsRoomSelection => SelectedEquipmentGroup?.IsRoomDevice == true;
    public bool IsModelRequired => SelectedEquipmentGroup is not null && !SelectedEquipmentGroup.IsPcAssembly;

    public string? SelectedEquipmentModel
    {
        get => _selectedEquipmentModel;
        set
        {
            if (!SetProperty(ref _selectedEquipmentModel, value)) return;
            UpdateAutoInventoryNumber();
        }
    }

    public string UnitInventoryNumber { get => _unitInventoryNumber; set => SetProperty(ref _unitInventoryNumber, value); }
    public string UnitSerialNumber { get => _unitSerialNumber; set => SetProperty(ref _unitSerialNumber, value); }

    public EmployeeRecord? SelectedEmployee
    {
        get => _selectedEmployee;
        set
        {
            if (!SetProperty(ref _selectedEmployee, value)) return;
            if (value is not null && CanSelectNewUnitRoom)
            {
                if (!string.IsNullOrWhiteSpace(value.Building) && BuildingOptions.Contains(value.Building))
                {
                    _suppressDraftLocationRule = true;
                    try
                    {
                        _newUnitBuilding = value.Building;
                        _newUnitRoom = (!string.IsNullOrWhiteSpace(value.Room) && RoomOptions.Contains(value.Room)) ? value.Room : _newUnitRoom;
                        OnPropertyChanged(nameof(NewUnitBuilding));
                        OnPropertyChanged(nameof(NewUnitRoom));
                        OnPropertyChanged(nameof(CanSelectNewUnitRoom));
                        OnPropertyChanged(nameof(CanSelectNewUnitEmployee));
                    }
                    finally { _suppressDraftLocationRule = false; }
                }
            }
        }
    }

    public bool AssignToWarehouse
    {
        get => _assignToWarehouse;
        set
        {
            if (!SetProperty(ref _assignToWarehouse, value)) return;
            if (value)
            {
                SelectedEmployee = null;
                _suppressDraftLocationRule = true;
                try
                {
                    _newUnitBuilding = "Склад";
                    _newUnitRoom = "—";
                    OnPropertyChanged(nameof(NewUnitBuilding));
                    OnPropertyChanged(nameof(NewUnitRoom));
                }
                finally { _suppressDraftLocationRule = false; }
            }
            OnPropertyChanged(nameof(CanSelectNewUnitRoom));
            OnPropertyChanged(nameof(CanSelectNewUnitEmployee));
        }
    }

    public LocationRecord? SelectedLocation { get => _selectedLocation; set => SetProperty(ref _selectedLocation, value); }

    public string? NewUnitBuilding
    {
        get => _newUnitBuilding;
        set
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();
            if (!SetProperty(ref _newUnitBuilding, normalized)) return;

            if (_suppressDraftLocationRule) return;
            _suppressDraftLocationRule = true;
            try
            {
                if (normalized is "—" or "Склад")
                {
                    _newUnitRoom = "—";
                    _selectedEmployee = null;
                    OnPropertyChanged(nameof(NewUnitRoom));
                    OnPropertyChanged(nameof(SelectedEmployee));
                }
                else if (_assignToWarehouse)
                {
                    _assignToWarehouse = false;
                    OnPropertyChanged(nameof(AssignToWarehouse));
                }
            }
            finally { _suppressDraftLocationRule = false; }

            OnPropertyChanged(nameof(CanSelectNewUnitRoom));
            OnPropertyChanged(nameof(CanSelectNewUnitEmployee));
        }
    }

    public bool CanSelectNewUnitRoom => !string.IsNullOrWhiteSpace(_newUnitBuilding) && _newUnitBuilding is not "—" and not "Склад";

    public bool CanSelectNewUnitEmployee =>
        CanSelectNewUnitRoom &&
        !AssignToWarehouse &&
        !string.IsNullOrWhiteSpace(_newUnitRoom) &&
        _newUnitRoom != "—";

    public string? NewUnitRoom
    {
        get => _newUnitRoom;
        set
        {
            var normalized = CanSelectNewUnitRoom && !string.IsNullOrWhiteSpace(value) ? value.Trim() : "—";
            if (!SetProperty(ref _newUnitRoom, normalized)) return;
            if (normalized == "—")
            {
                _selectedEmployee = null;
                OnPropertyChanged(nameof(SelectedEmployee));
            }
            OnPropertyChanged(nameof(CanSelectNewUnitEmployee));
        }
    }

    public string EquipmentStatusMessage { get => _equipmentStatusMessage; set => SetProperty(ref _equipmentStatusMessage, value); }

    public EmployeeRecord? SelectedTicketEmployee { get => _selectedTicketEmployee; set { if (SetProperty(ref _selectedTicketEmployee, value)) RefreshTicketInventories(); } }
    public string TicketDeviceType { get => _ticketDeviceType; set { if (SetProperty(ref _ticketDeviceType, value)) RefreshTicketInventories(); } }
    public string TicketTargetInventory { get => _ticketTargetInventory; set => SetProperty(ref _ticketTargetInventory, value ?? string.Empty); }
    public string TicketSymptom { get => _ticketSymptom; set => SetProperty(ref _ticketSymptom, value); }
    public string? TicketDetailOption { get => _ticketDetailOption; set => SetProperty(ref _ticketDetailOption, value); }
    public string TicketReviewStatus { get => _ticketReviewStatus; set => SetProperty(ref _ticketReviewStatus, value); }
    public string TicketServiceCenterName { get => _ticketServiceCenterName; set => SetProperty(ref _ticketServiceCenterName, value); }
    public string TicketPreviewRepairPlace { get => _ticketPreviewRepairPlace; set => SetProperty(ref _ticketPreviewRepairPlace, value); }
    public string TicketStatusMessage { get => _ticketStatusMessage; set => SetProperty(ref _ticketStatusMessage, value); }

    public int EquipmentTotal => EquipmentGroups.Sum(g => g.TotalCount);
    public int EquipmentWorkingTotal => EquipmentGroups.Sum(g => g.WorkingCount);
    public int EquipmentRepairTotal => EquipmentGroups.Sum(g => g.BrokenOrRepairCount);

    public IRelayCommand AddEquipmentUnitCommand { get; private set; } = null!;
    public IRelayCommand RefreshPcCatalogCommand { get; private set; } = null!;
    public IRelayCommand ClearLocationSelectionCommand { get; private set; } = null!;
    public IRelayCommand ClearEmployeeSelectionCommand { get; private set; } = null!;
    public IRelayCommand ExpandAllEquipmentCommand { get; private set; } = null!;
    public IRelayCommand CollapseAllEquipmentCommand { get; private set; } = null!;
    public IRelayCommand<EquipmentUnitDetail> SelectEquipmentUnitCommand { get; private set; } = null!;
    public IRelayCommand<EquipmentUnitDetail> StartWriteOffCommand { get; private set; } = null!;
    public IRelayCommand<EquipmentUnitDetail> StartReplaceCommand { get; private set; } = null!;
    public IRelayCommand ProceedToPasswordStepCommand { get; private set; } = null!;
    public IRelayCommand ConfirmWriteOffPasswordCommand { get; private set; } = null!;
    public IRelayCommand SubmitWriteOffMemoCommand { get; private set; } = null!;
    public IRelayCommand CancelWriteOffCommand { get; private set; } = null!;
    public IRelayCommand ConfirmReplaceCommand { get; private set; } = null!;
    public IRelayCommand CancelReplaceCommand { get; private set; } = null!;
    public IRelayCommand<EquipmentUnitDetail> SetUnitWorkingCommand { get; private set; } = null!;
    public IRelayCommand<EquipmentUnitDetail> ConfirmDetectedProblemCommand { get; private set; } = null!;
    public IRelayCommand<EquipmentUnitDetail> ApplyServiceCenterCommand { get; private set; } = null!;
    public IRelayCommand SubmitSupportTicketCommand { get; private set; } = null!;

    private void InitEquipmentCommands()
    {
        AddEquipmentUnitCommand = new RelayCommand(AddEquipmentUnit);
        RefreshPcCatalogCommand = new RelayCommand(() =>
        {
            RefreshPcAssemblyCatalogFromDocuments();
            RefreshAllComponentUnitPickers();
        });
        ClearLocationSelectionCommand = new RelayCommand(() =>
        {
            SelectedLocation = null;
            _assignToWarehouse = false;
            OnPropertyChanged(nameof(AssignToWarehouse));
            NewUnitBuilding = "—";
            NewUnitRoom = "—";
            SelectedEmployee = null;
        });
        ClearEmployeeSelectionCommand = new RelayCommand(() => SelectedEmployee = null);
        ExpandAllEquipmentCommand = new RelayCommand(() => SetAllEquipmentExpanded(true));
        CollapseAllEquipmentCommand = new RelayCommand(() => SetAllEquipmentExpanded(false));
        SelectEquipmentUnitCommand = new RelayCommand<EquipmentUnitDetail>(u => { if (u is not null) SelectedEquipmentUnit = u; });
        StartWriteOffCommand = new RelayCommand<EquipmentUnitDetail>(u =>
        {
            var target = u ?? SelectedEquipmentUnit;
            if (target is null || target.IsWriteOffApproved) return;
            SelectedEquipmentUnit = target;
            OpenWriteOffWarningForSelected();
        });
        StartReplaceCommand = new RelayCommand<EquipmentUnitDetail>(OpenReplaceOverlayForUnit);
        ProceedToPasswordStepCommand = new RelayCommand(() => SetWriteOffStep("Password"));
        ConfirmWriteOffPasswordCommand = new RelayCommand(ConfirmWriteOffPassword);
        SubmitWriteOffMemoCommand = new RelayCommand(SubmitWriteOffMemo);
        CancelWriteOffCommand = new RelayCommand(() => { IsWriteOffOverlayOpen = false; WriteOffPassword = string.Empty; WriteOffPasswordError = string.Empty; });
        ConfirmReplaceCommand = new RelayCommand(ConfirmReplace);
        CancelReplaceCommand = new RelayCommand(() => { IsReplaceOverlayOpen = false; ReplacePassword = string.Empty; ReplacePasswordError = string.Empty; ReplaceCompatibilityError = string.Empty; });
        SetUnitWorkingCommand = new RelayCommand<EquipmentUnitDetail>(u => { if (u is not null) { u.State = "Рабочая"; RefreshAllGroupCounts(); } });
        ConfirmDetectedProblemCommand = new RelayCommand<EquipmentUnitDetail>(ConfirmDetectedProblem);
        ApplyServiceCenterCommand = new RelayCommand<EquipmentUnitDetail>(u => { if (u is not null) u.RepairLocationSelection = "В сервисном центре"; });
        SubmitSupportTicketCommand = new RelayCommand(SubmitSupportTicket);
    }

    private void OpenReplaceOverlayForUnit(EquipmentUnitDetail? unit)
    {
        var target = unit ?? SelectedEquipmentUnit;
        if (target is null || target.IsWriteOffApproved) return;

        SelectedEquipmentUnit = target;
        _replacementTargetEquipment = target;
        ReplacePassword = string.Empty;
        ReplacePasswordError = string.Empty;
        ReplaceCompatibilityError = string.Empty;

        ReplacementCandidateUnits.Clear();
        var compGroup = TemplateGroups.FirstOrDefault(g => g.CategoryName == "Комплектующее");
        if (compGroup is not null)
        {
            var candidateTemplates = compGroup.Templates.Where(t => !string.Equals(t.Code, "OS", StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(target.GroupCode) && target.GroupCode != "PC")
                candidateTemplates = candidateTemplates.Where(t => string.Equals(t.Code, target.GroupCode, StringComparison.OrdinalIgnoreCase));

            foreach (var free in candidateTemplates
                .SelectMany(t => t.ModelEntries)
                .SelectMany(m => m.PhysicalUnits)
                .Where(u => u.IsFree))
            {
                ReplacementCandidateUnits.Add(free);
            }
        }

        SelectedReplacementCandidateUnit = ReplacementCandidateUnits.FirstOrDefault();
        IsReplaceOverlayOpen = true;
    }

    private void ConfirmReplace()
    {
        if (ReplacePassword != "1111")
        {
            ReplacePasswordError = "Неверный пароль (ожидается: 1111).";
            return;
        }
        ReplacePasswordError = string.Empty;

        var target = _replacementTargetEquipment ?? SelectedEquipmentUnit;
        var candidate = SelectedReplacementCandidateUnit;
        if (target is null || candidate is null || !candidate.IsFree)
        {
            ReplaceCompatibilityError = "Выберите свободную физическую единицу на складе.";
            return;
        }

        if (!AreCriteriaCompatible(target.ComponentCriteria, candidate.Criteria, out var reason))
        {
            ReplaceCompatibilityError = $"Несовместимость при замене: {reason}";
            return;
        }

        ReplaceCompatibilityError = string.Empty;

        foreach (var oldUnit in target.BoundComponentUnits)
        {
            if (!oldUnit.IsWrittenOff)
                oldUnit.AssignedPcInventory = string.Empty;
        }
        target.BoundComponentUnits.Clear();

        candidate.AssignedPcInventory = target.InventoryNumber;
        target.BoundComponentUnits.Add(candidate);
        target.ModelName = candidate.ModelTitle;
        target.ComponentCriteria = new Dictionary<string, string>(candidate.Criteria, StringComparer.OrdinalIgnoreCase);
        target.ComponentsSummary = $"Заменено на {candidate.ModelTitle} [{candidate.InventoryNumber}]";
        target.AddFaultHistory($"Замена по Shift+Alt+R на {candidate.ModelTitle} [{candidate.InventoryNumber}]", "Замена", "ОК");

        foreach (var grp in EquipmentGroups)
            grp.RebuildModelSubgroups();

        RefreshAllComponentUnitPickers();
        NotifyEquipmentMetrics();

        IsReplaceOverlayOpen = false;
        ReplacePassword = string.Empty;
        EquipmentStatusMessage = $"Выполнена замена для {target.InventoryNumber} на {candidate.InventoryNumber} ({candidate.ModelTitle}).";
    }

    public bool TryReplaceComponentUnit(ComponentUnitItem oldUnit, ComponentUnitItem candidate, string password, out string error)
    {
        error = string.Empty;
        if (password != "1111")
        {
            error = "Неверный пароль (ожидается: 1111).";
            return false;
        }

        if (candidate is null || !candidate.IsFree)
        {
            error = "Выберите свободную единицу комплектующего на складе.";
            return false;
        }

        if (!string.Equals(oldUnit.ComponentCode, candidate.ComponentCode, StringComparison.OrdinalIgnoreCase))
        {
            error = $"Несовместимые типы: {oldUnit.ComponentCode} и {candidate.ComponentCode}.";
            return false;
        }

        if (!AreCriteriaCompatible(oldUnit.Criteria, candidate.Criteria, out var reason))
        {
            error = $"Несовместимость моделей: {reason}";
            return false;
        }

        var ownerPc = oldUnit.AssignedPcInventory;
        oldUnit.AssignedPcInventory = string.Empty;
        oldUnit.IsUsed = true;

        candidate.AssignedPcInventory = ownerPc;

        var compGroup = TemplateGroups.FirstOrDefault(g => g.CategoryName == "Комплектующее");
        if (compGroup is not null)
        {
            foreach (var model in compGroup.Templates.SelectMany(t => t.ModelEntries))
            {
                if (model.PhysicalUnits.Contains(oldUnit) || model.PhysicalUnits.Contains(candidate))
                    model.RefreshUnitStats();
            }
        }

        if (!string.IsNullOrWhiteSpace(ownerPc))
        {
            var pcUnit = EquipmentGroups.SelectMany(g => g.Units).FirstOrDefault(u => string.Equals(u.InventoryNumber, ownerPc, StringComparison.OrdinalIgnoreCase));
            if (pcUnit is not null)
            {
                pcUnit.BoundComponentUnits.Remove(oldUnit);
                if (!pcUnit.BoundComponentUnits.Contains(candidate))
                    pcUnit.BoundComponentUnits.Add(candidate);
                pcUnit.AddFaultHistory($"Замена комплектующего {oldUnit.InventoryNumber} на {candidate.InventoryNumber} ({candidate.ModelTitle})", "Замена", "ОК");
            }
        }

        RefreshAllComponentUnitPickers();
        ModelStatusMessage = $"Выполнена замена {oldUnit.InventoryNumber} → {candidate.InventoryNumber} ({candidate.ModelTitle}).";
        return true;
    }

    private static bool AreCriteriaCompatible(
        IReadOnlyDictionary<string, string> currentCriteria,
        IReadOnlyDictionary<string, string> candidateCriteria,
        out string reason)
    {
        reason = string.Empty;
        string[] strictKeys = ["socket", "ddr", "formFactor", "pciInterface", "iface"];
        foreach (var key in strictKeys)
        {
            if (currentCriteria.TryGetValue(key, out var curVal) &&
                candidateCriteria.TryGetValue(key, out var newVal) &&
                !string.IsNullOrWhiteSpace(curVal) && curVal != "—" &&
                !string.IsNullOrWhiteSpace(newVal) && newVal != "—" &&
                !string.Equals(curVal, newVal, StringComparison.OrdinalIgnoreCase))
            {
                reason = $"параметр {key}: было «{curVal}», выбрано «{newVal}».";
                return false;
            }
        }
        return true;
    }

    private void HandleUnitWriteOffApproved(EquipmentUnitDetail unit)
    {
        var group = EquipmentGroups.FirstOrDefault(g => g.Units.Contains(unit));
        group?.MoveUnitToBottomIfWriteOffApproved(unit);
        RefreshAllGroupCounts();
    }

    public void OpenWriteOffWarningForSelected()
    {
        if (SelectedEquipmentUnit is null || SelectedEquipmentUnit.IsWriteOffApproved) return;
        WriteOffPassword = string.Empty;
        WriteOffPasswordError = string.Empty;
        MemoDeviceName = SelectedEquipmentUnit.ModelName;
        MemoInventoryNumber = SelectedEquipmentUnit.InventoryNumber;
        MemoDepartment = SelectedEquipmentUnit.Department;
        MemoDate = DateTime.Now.ToString("dd.MM.yyyy");
        SetWriteOffStep("Warning");
        IsWriteOffOverlayOpen = true;
    }

    private void SetWriteOffStep(string step)
    {
        _writeOffStep = step;
        OnPropertyChanged(nameof(IsWriteOffWarningStep));
        OnPropertyChanged(nameof(IsWriteOffPasswordStep));
        OnPropertyChanged(nameof(IsWriteOffMemoStep));
    }

    private void ConfirmWriteOffPassword()
    {
        if (WriteOffPassword == "1111")
        {
            WriteOffPasswordError = string.Empty;
            SetWriteOffStep("Memo");
        }
        else
        {
            WriteOffPasswordError = "Неверный пароль (заглушка: 1111).";
        }
    }

    private void SubmitWriteOffMemo()
    {
        var unit = SelectedEquipmentUnit;
        if (unit is null) return;

        IsWriteOffOverlayOpen = false;
        unit.IsPendingWriteOff = true;
        unit.IsWriteOffApproved = false;
        unit.State = "На списании";
        unit.AddFaultHistory(string.IsNullOrWhiteSpace(MemoReason) ? "Списание по служебной записке" : MemoReason, "Списание", "Ожидает");
        EquipmentStatusMessage = $"Служебная записка по {unit.InventoryNumber} отправлена. Одобрение через 20 сек.";

        _ = Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(20));
            Dispatcher.UIThread.Post(() =>
            {
                unit.IsPendingWriteOff = false;
                unit.IsWriteOffApproved = true;
                unit.State = "Списана";
                unit.IsSelected = false;

                foreach (var bound in unit.BoundComponentUnits)
                {
                    if (bound.IsOperatingSystem)
                    {
                        bound.IsWrittenOff = true;
                        bound.AssignedPcInventory = "СПИСАНО (ОС)";
                    }
                    else
                    {
                        bound.IsWrittenOff = false;
                        bound.IsUsed = true;
                        bound.AssignedPcInventory = string.Empty;
                    }
                }

                var compGroup = TemplateGroups.FirstOrDefault(g => g.CategoryName == "Комплектующее");
                if (compGroup is not null)
                {
                    foreach (var model in compGroup.Templates.SelectMany(t => t.ModelEntries))
                        model.RefreshUnitStats();
                }

                RefreshAllComponentUnitPickers();
                EquipmentStatusMessage = $"Списание {unit.InventoryNumber} одобрено. Комплектующие (кроме ОС) возвращены на склад как Б/У.";
            });
        });
    }

    private void RebuildPlacementOptions()
    {
        var prevBuilding = _newUnitBuilding;
        var prevRoom = _newUnitRoom;

        BuildingOptions.Clear();
        BuildingOptions.Add("—");
        BuildingOptions.Add("Склад");
        foreach (var b in Locations.Select(l => l.Building).Concat(Employees.Select(e => e.Building)).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal))
            if (!BuildingOptions.Contains(b)) BuildingOptions.Add(b);

        RoomOptions.Clear();
        RoomOptions.Add("—");
        foreach (var r in Locations.Select(l => l.Room).Concat(Employees.Select(e => e.Room)).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal))
            if (!RoomOptions.Contains(r)) RoomOptions.Add(r);

        EmployeeNameOptions.Clear();
        EmployeeNameOptions.Add("—");
        foreach (var name in Employees.Select(e => e.FullName).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal))
            if (!EmployeeNameOptions.Contains(name)) EmployeeNameOptions.Add(name);

        if (!string.IsNullOrWhiteSpace(prevBuilding) && BuildingOptions.Contains(prevBuilding))
            _newUnitBuilding = prevBuilding;
        if (!string.IsNullOrWhiteSpace(prevRoom) && RoomOptions.Contains(prevRoom))
            _newUnitRoom = prevRoom;
    }

    private void NotifyEquipmentMetrics()
    {
        OnPropertyChanged(nameof(EquipmentTotal));
        OnPropertyChanged(nameof(EquipmentWorkingTotal));
        OnPropertyChanged(nameof(EquipmentRepairTotal));
    }

    private void SyncCategoryModelsIntoGroup(EquipmentGroupRow? group)
    {
        if (group is null) return;
        var template = TemplateGroups.SelectMany(g => g.Templates).FirstOrDefault(t => t.Code == group.Code);
        if (template is null) return;

        var savedModels = template.ModelEntries
            .Select(e => e.Title)
            .Concat(template.Models)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        foreach (var model in savedModels)
            if (!group.Models.Contains(model)) group.Models.Insert(0, model);
    }

    private int ResolveModelIndex(EquipmentGroupRow group, string? modelLabel)
    {
        if (string.IsNullOrWhiteSpace(modelLabel))
            return 1;

        var idx = group.Models.IndexOf(modelLabel);
        if (idx >= 0)
            return Math.Clamp(idx + 1, 1, 9999);

        var distinctExisting = group.Units
            .Select(u => u.ModelName)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var existingIdx = distinctExisting.IndexOf(modelLabel);
        return Math.Clamp((existingIdx >= 0 ? existingIdx : distinctExisting.Count) + 1, 1, 9999);
    }

    private string BuildInventoryNumber(EquipmentGroupRow group, string? modelLabel)
    {
        var modelIndex = ResolveModelIndex(group, modelLabel);
        var nextUnitSeq = string.IsNullOrWhiteSpace(modelLabel)
            ? group.Units.Count + 1
            : group.Units.Count(u => string.Equals(u.ModelName, modelLabel, StringComparison.Ordinal)) + 1;

        return $"{group.InventoryDigit}{modelIndex}{nextUnitSeq:000000}";
    }

    private void UpdateAutoInventoryNumber()
    {
        if (SelectedEquipmentGroup is null) return;
        UnitInventoryNumber = BuildInventoryNumber(SelectedEquipmentGroup, SelectedEquipmentModel);
    }

    private static string CompactComponentName(DocumentComponentEntry entry)
    {
        var raw = string.IsNullOrWhiteSpace(entry.ModelName) ? entry.DisplayName : entry.ModelName;
        var idx = raw.IndexOf(',');
        var head = idx > 0 ? raw[..idx].Trim() : raw.Trim();
        return string.IsNullOrWhiteSpace(head) ? entry.DisplayName : head;
    }

    private void AddEquipmentUnit()
    {
        var group = SelectedEquipmentGroup;
        if (group is null) return;

        RebuildPlacementOptions();
        SyncCategoryModelsIntoGroup(group);

        string modelLabel;
        string componentsSummary = string.Empty;
        var boundUnitsToAttach = new List<ComponentUnitItem>();

        if (group.IsPcAssembly)
        {
            RefreshPcAssemblyCatalogFromDocuments();
            var activeRams = GetSelectedAssemblyRams();
            var activeStorages = GetSelectedAssemblyStorages();
            var storageSlotInterfaces = GetSelectedAssemblyStorageSlotInterfaces();
            var activeGpus = GetSelectedAssemblyGpus();
            var gpuPciCounts = GetSelectedAssemblyGpuPciCounts();
            var gpuBusTypes = GetSelectedAssemblyGpuBusTypes();
            var portBindings = GetSelectedGpuPortBindings();

            var report = MatrixPcCompatibilityValidator.ValidateFromDocuments(
                AssemblyBoard,
                AssemblyCpu,
                activeRams.FirstOrDefault(),
                AssemblyPsu,
                activeGpus.FirstOrDefault(),
                activeStorages.FirstOrDefault(),
                AssemblyMonitor,
                AssemblyMouse,
                AssemblyKeyboard,
                AssemblyOs,
                activeRams,
                activeGpus,
                gpuPciCounts,
                portBindings,
                gpuBusTypes,
                activeStorages,
                storageSlotInterfaces);

            IsPcAssemblyCompatible = report.IsValidForAssembly;
            PcCompatibilityMessage = report.Summary;
            PcCompatibilityLines.Clear();
            foreach (var line in report.Lines)
                PcCompatibilityLines.Add(line);

            if (!report.IsValidForAssembly)
            {
                EquipmentStatusMessage = $"Сборка ПК отклонена по матрице: {report.Summary}";
                return;
            }

            var missingUnits = new List<string>();
            void CheckRequiredUnit(string label, DocumentComponentEntry? doc, ComponentUnitItem? unit)
            {
                if (doc is null) return;
                if (unit is null || !unit.IsFree)
                    missingUnits.Add(label);
                else if (boundUnitsToAttach.Any(x => string.Equals(x.InventoryNumber, unit.InventoryNumber, StringComparison.OrdinalIgnoreCase)))
                    missingUnits.Add($"{label} (дубль {unit.InventoryNumber})");
                else
                    boundUnitsToAttach.Add(unit);
            }

            CheckRequiredUnit("MOT", AssemblyBoard, SelectedAssemblyBoardUnit);
            CheckRequiredUnit("CPU", AssemblyCpu, SelectedAssemblyCpuUnit);
            CheckRequiredUnit("PSU", AssemblyPsu, SelectedAssemblyPsuUnit);
            CheckRequiredUnit("MOU", AssemblyMouse, SelectedAssemblyMouseUnit);
            CheckRequiredUnit("KEY", AssemblyKeyboard, SelectedAssemblyKeyboardUnit);
            CheckRequiredUnit("OS", AssemblyOs, SelectedAssemblyOsUnit);

            foreach (var slot in AssemblyStorageSlots.Where(s => s.SelectedComponent is not null))
                CheckRequiredUnit($"STO#{slot.SlotIndex}", slot.SelectedComponent, slot.SelectedUnit);

            foreach (var slot in AssemblyRamSlots.Where(s => s.SelectedComponent is not null))
                CheckRequiredUnit($"RAM#{slot.SlotIndex}", slot.SelectedComponent, slot.SelectedUnit);

            foreach (var slot in AssemblyGpuSlots.Where(s => s.SelectedComponent is not null))
                CheckRequiredUnit($"GPU#{slot.SlotIndex}", slot.SelectedComponent, slot.SelectedUnit);

            foreach (var portSlot in AssemblyGpuPortSlots.Where(p => p.SelectedMonitor is not null))
                CheckRequiredUnit($"MON@{portSlot.PortLabel}", portSlot.SelectedMonitor, portSlot.SelectedUnit);

            if (missingUnits.Count > 0)
            {
                EquipmentStatusMessage = $"Сборка ПК отклонена: нет свободных физических единиц на складе для {string.Join(", ", missingUnits)}.";
                return;
            }

            var coreParts = new List<string>();
            if (AssemblyBoard is not null) coreParts.Add(CompactComponentName(AssemblyBoard));
            if (AssemblyCpu is not null) coreParts.Add(CompactComponentName(AssemblyCpu));
            if (activeRams.Count > 0)
            {
                var ramNames = activeRams.Select(CompactComponentName).Distinct(StringComparer.OrdinalIgnoreCase);
                coreParts.Add($"RAM ×{activeRams.Count} ({string.Join(" + ", ramNames)})");
            }
            if (AssemblyPsu is not null) coreParts.Add(CompactComponentName(AssemblyPsu));
            if (AssemblyGpuSlots.Any(s => s.SelectedComponent is not null))
            {
                var gpuParts = AssemblyGpuSlots
                    .Where(s => s.SelectedComponent is not null)
                    .Select(s => $"PCI#{s.SlotIndex}: {CompactComponentName(s.SelectedComponent!)}");
                coreParts.Add(string.Join(" + ", gpuParts));
            }
            if (AssemblyStorageSlots.Any(s => s.SelectedComponent is not null))
            {
                var stoParts = AssemblyStorageSlots
                    .Where(s => s.SelectedComponent is not null)
                    .Select(s => $"STO#{s.SlotIndex}: {CompactComponentName(s.SelectedComponent!)}");
                coreParts.Add(string.Join(" + ", stoParts));
            }
            if (AssemblyOs is not null) coreParts.Add($"{CompactComponentName(AssemblyOs)} [СПИСАНО]");

            modelLabel = coreParts.Count > 0
                ? $"ПК: {string.Join(" / ", coreParts)}"
                : "ПК (сборка)";

            var fullList = new List<string>();
            if (AssemblyBoard is not null) fullList.Add($"MOT: {AssemblyBoard.DisplayName} [{SelectedAssemblyBoardUnit!.InventoryNumber}]");
            if (AssemblyCpu is not null) fullList.Add($"CPU: {AssemblyCpu.DisplayName} [{SelectedAssemblyCpuUnit!.InventoryNumber}]");
            foreach (var slot in AssemblyRamSlots.Where(s => s.SelectedComponent is not null))
                fullList.Add($"RAM#{slot.SlotIndex}: {slot.SelectedComponent!.DisplayName} [{slot.SelectedUnit!.InventoryNumber}]");
            if (AssemblyPsu is not null) fullList.Add($"PSU: {AssemblyPsu.DisplayName} [{SelectedAssemblyPsuUnit!.InventoryNumber}]");
            foreach (var slot in AssemblyGpuSlots.Where(s => s.SelectedComponent is not null))
                fullList.Add($"PCI#{slot.SlotIndex} ({slot.BusType}): {slot.SelectedComponent!.DisplayName} [{slot.SelectedUnit!.InventoryNumber}]");
            foreach (var portSlot in AssemblyGpuPortSlots.Where(p => p.SelectedMonitor is not null))
                fullList.Add($"{portSlot.PortLabel} → MON: {portSlot.SelectedMonitor!.DisplayName} [{portSlot.SelectedUnit!.InventoryNumber}]");
            foreach (var slot in AssemblyStorageSlots.Where(s => s.SelectedComponent is not null))
                fullList.Add($"STO#{slot.SlotIndex} ({slot.BusType}): {slot.SelectedComponent!.DisplayName} [{slot.SelectedUnit!.InventoryNumber}]");
            if (AssemblyOs is not null) fullList.Add($"OS: {AssemblyOs.DisplayName} [{SelectedAssemblyOsUnit!.InventoryNumber}, списана при установке]");
            if (AssemblyMouse is not null) fullList.Add($"MOU: {AssemblyMouse.DisplayName} [{SelectedAssemblyMouseUnit!.InventoryNumber}]");
            if (AssemblyKeyboard is not null) fullList.Add($"KEY: {AssemblyKeyboard.DisplayName} [{SelectedAssemblyKeyboardUnit!.InventoryNumber}]");

            componentsSummary = $"Состав: {string.Join(" · ", fullList)}";
        }
        else
        {
            if (string.IsNullOrWhiteSpace(SelectedEquipmentModel))
            {
                EquipmentStatusMessage = "Выберите модель из сохранённых в этой категории.";
                return;
            }
            modelLabel = SelectedEquipmentModel.Trim();
            componentsSummary = $"Тип: {group.TemplateName} · Модель: {modelLabel}";
        }

        var serial = string.IsNullOrWhiteSpace(UnitSerialNumber) ? "—" : UnitSerialNumber.Trim();

        string building = string.IsNullOrWhiteSpace(NewUnitBuilding) ? "—" : NewUnitBuilding.Trim();
        string room = string.IsNullOrWhiteSpace(NewUnitRoom) ? "—" : NewUnitRoom.Trim();
        string dept = string.Empty;
        string employee = "—";

        if (AssignToWarehouse || building is "—" or "Склад")
        {
            building = "Склад";
            room = "—";
            dept = "Склад";
            employee = "—";
        }
        else
        {
            dept = Locations.FirstOrDefault(l => l.Building == building && l.Room == room)?.Department ?? string.Empty;
            if (room != "—" && SelectedEmployee is not null)
            {
                employee = SelectedEmployee.FullName;
                if (string.IsNullOrWhiteSpace(dept))
                    dept = SelectedEmployee.Department;
            }
        }

        var invNumber = BuildInventoryNumber(group, modelLabel);
        UnitInventoryNumber = invNumber;

        var unit = new EquipmentUnitDetail(RefreshAllGroupCounts, HandleUnitWriteOffApproved)
        {
            InventoryNumber = invNumber,
            SerialNumber = serial,
            ModelName = modelLabel,
            GroupCode = group.Code,
            ComponentsSummary = componentsSummary,
            BuildingOptions = BuildingOptions.ToArray(),
            RoomOptions = RoomOptions.ToArray(),
            EmployeeOptions = EmployeeNameOptions.ToArray(),
            DetectedProblemOptions = ["Подтверждена", "Другое"]
        };
        unit.SetInitialPlacement(building, room, employee, dept);

        if (group.IsPcAssembly)
        {
            foreach (var compUnit in boundUnitsToAttach)
            {
                if (compUnit.IsOperatingSystem)
                {
                    compUnit.IsWrittenOff = true;
                    compUnit.AssignedPcInventory = $"СПИСАНО (ОС → {invNumber})";
                    unit.BoundComponentUnits.Add(compUnit);
                    var compGroup = TemplateGroups.FirstOrDefault(g => g.CategoryName == "Комплектующее");
                    var model = compGroup?.Templates.SelectMany(t => t.ModelEntries).FirstOrDefault(m => m.PhysicalUnits.Contains(compUnit));
                    model?.RefreshUnitStats();
                }
                else
                {
                    BindUnitToPc(compUnit, invNumber, unit);
                }
            }

            RefreshAllComponentUnitPickers();
            unit.AddFaultHistory($"Сборка по матрице из «Акты и ревизия»: {PcCompatibilityMessage}", "Сборка ПК", "ОК");
        }

        group.Units.Add(unit);
        group.RebuildModelSubgroups();
        SelectedEquipmentUnit = unit;
        group.IsExpanded = true;
        UpdateAutoInventoryNumber();
        UnitSerialNumber = string.Empty;
        NotifyEquipmentMetrics();
        EquipmentStatusMessage = $"Добавлено в конец списка: {group.Code} · {unit.InventoryNumber} · {modelLabel} ({unit.Building}, каб.: {unit.Room}, сотрудник: {unit.AssignedPerson}).";
    }

    private void RefreshTicketInventories()
    {
        TicketTargetInventories.Clear();
        var emp = SelectedTicketEmployee;
        if (emp is null) return;

        if (TicketDeviceType is "Компьютеры" or "Мониторы" or "Клавиатура" or "Мыши")
        {
            var inv = TicketDeviceType switch { "Компьютеры" => emp.PcInventoryNumber, "Мониторы" => emp.MonitorInv, "Клавиатура" => emp.KeyboardInv, _ => emp.MouseInv };
            if (!string.IsNullOrWhiteSpace(inv)) TicketTargetInventories.Add(inv);
        }
        else
        {
            var code = TicketDeviceType switch { "Принтеры" => "PRN-LAS", "МФУ" => "MFP", "Сканеры" => "SCN", _ => "PLT" };
            var grp = EquipmentGroups.FirstOrDefault(g => g.Code == code);
            if (grp is not null)
                foreach (var u in grp.Units.Where(u => u.Building == emp.Building && u.Room == emp.Room))
                    TicketTargetInventories.Add(u.InventoryNumber);
        }
        TicketTargetInventory = TicketTargetInventories.FirstOrDefault() ?? string.Empty;
    }

    private void SubmitSupportTicket()
    {
        if (SelectedTicketEmployee is null || string.IsNullOrWhiteSpace(TicketTargetInventory)) { TicketStatusMessage = "Нет доступного устройства."; return; }
        SubmittedTickets.Insert(0, new SupportTicketRecord
        {
            TicketId = $"TCK-{1000 + SubmittedTickets.Count + 1}",
            CreatedAt = DateTime.Now.ToString("HH:mm:ss"),
            AuthorSummary = SelectedTicketEmployee.DisplayTitle,
            DeviceSummary = $"{TicketDeviceType} [{TicketTargetInventory}]",
            SymptomChain = $"{TicketSymptom} -> {TicketDetailOption}",
            DiagnosedFault = "Диагностика в разделе «Оргтехника»",
            ReviewStatus = TicketReviewStatus
        });
        TicketStatusMessage = "Тикет создан.";
    }

    private void ConfirmDetectedProblem(EquipmentUnitDetail? u)
    {
        if (u is null) return;
        var problem = u.DetectedProblemSelection == "Другое"
            ? (string.IsNullOrWhiteSpace(u.CustomDetectedProblem) ? "Другое" : u.CustomDetectedProblem.Trim())
            : u.DetectedProblemSelection;
        u.FaultDescription = problem;
        u.AddFaultHistory(problem, "Диагностика", "Открыта");
        if (u.State == "Рабочая") u.State = "Сломана";
        RefreshAllGroupCounts();
    }

    private void SetAllEquipmentExpanded(bool expanded)
    {
        foreach (var g in EquipmentGroups)
        {
            g.IsExpanded = expanded;
            foreach (var sub in g.ModelSubgroups) sub.IsExpanded = expanded;
        }
    }

    private void RefreshAllGroupCounts() { foreach (var g in EquipmentGroups) g.RefreshCounts(); NotifyEquipmentMetrics(); }

    private IEnumerable<CriterionFieldItem> BuildEquipmentCriteria(string code) => code switch
    {
        "PRN-LAS" => [CreateCombo("brand", "Производитель", true, false, "HP", "Canon", "Brother", "Kyocera", "Ricoh", "Xerox", "Epson"), CreateCombo("tech", "Технология печати", true, false, "Лазерная", "Светодиодная (LED)", "Струйная", "Термотрансферная"), CreateCombo("colorMode", "Цветность", true, false, "Монохромная", "Цветная"), CreateCombo("paperFormat", "Формат", true, false, "A4", "A3"), CreateCombo("duplex", "Дуплекс", true, false, "Нет", "Автоматический"), CreateCombo("connectivity", "Подключение", true, false, "USB", "Ethernet", "USB + Ethernet", "Wi-Fi + Ethernet"), CreateSlider("speed", "Скорость печати", 10, 90, 1, 30, "стр/мин"), CreateFreeText("customName", "Название (необязательное)")],
        "MFP" => [CreateCombo("brand", "Производитель", true, false, "HP", "Canon", "Brother", "Kyocera", "Ricoh", "Xerox", "Konica Minolta", "Epson"), CreateCombo("tech", "Технология печати", true, false, "Лазерная", "Струйная", "Светодиодная (LED)"), CreateCombo("paperFormat", "Формат", true, false, "A4", "A3"), CreateCombo("adf", "Автоподатчик (ADF)", true, false, "Нет", "Односторонний", "Двусторонний (RADF/DSDF)"), CreateCombo("connectivity", "Подключение", true, false, "USB", "Ethernet", "USB + Ethernet", "Wi-Fi + Ethernet"), CreateSlider("speed", "Скорость печати", 10, 90, 1, 28, "стр/мин"), CreateFreeText("customName", "Название (необязательное)")],
        "SCN" => [CreateCombo("brand", "Производитель", true, false, "Canon", "Fujitsu / Ricoh", "HP", "Epson", "Brother", "Plustek"), CreateCombo("scanType", "Тип сканера", true, false, "Протяжный", "Планшетный", "Планшетный + ADF", "Книжный / планетарный"), CreateCombo("paperFormat", "Формат", true, false, "A4", "A3"), CreateCombo("dpi", "Оптическое разрешение", true, false, "600 dpi", "1200 dpi", "2400 dpi", "4800 dpi"), CreateCombo("duplex", "Двустороннее сканирование", true, false, "Нет", "Да"), CreateCombo("connectivity", "Интерфейс", true, false, "USB", "Ethernet", "USB + Ethernet", "Wi-Fi"), CreateFreeText("customName", "Название (необязательное)")],
        "PLT" => [CreateCombo("brand", "Производитель", true, false, "HP DesignJet", "Canon imagePROGRAF", "Epson SureColor"), CreateCombo("rollWidth", "Формат рулона", true, false, "24\" (A1)", "36\" (A0)", "44\" (B0+)", "60\""), CreateCombo("inkType", "Тип чернил", true, false, "Пигментные", "Водорастворимые", "Экосольвентные"), CreateCombo("colors", "Количество цветов", true, false, "4 цвета", "6 цветов", "8 цветов", "12 цветов"), CreateCombo("connectivity", "Подключение", true, false, "Ethernet", "USB + Ethernet", "Wi-Fi + Ethernet"), CreateFreeText("customName", "Название (необязательное)")],
        "MOU" => [CreateCombo("brand", "Производитель", true, false, "Logitech", "HP", "Dell", "Lenovo", "Microsoft", "ASUS", "A4Tech"), CreateCombo("connectivity", "Подключение", true, false, "Проводная (USB)", "Беспроводная (2.4 ГГц)", "Bluetooth", "Комбо (2.4 ГГц + BT)"), CreateCombo("sensor", "Сенсор", true, false, "Оптический", "Лазерный"), CreateCombo("dpi", "DPI", true, false, "800–1200", "1600–2400", "4000–8000", "12000+"), CreateCombo("buttons", "Кнопки", true, false, "3", "5", "6+"), CreateCombo("handedness", "Рука / хват", true, false, "Для правшей", "Для левшей", "Универсальная / симметричная"), CreateCombo("ergonomics", "Эргономика", true, false, "Симметричная", "Под правую руку", "Вертикальная"), CreateSlider("weight", "Вес", 45, 180, 5, 85, "г"), CreateFreeText("customName", "Название (необязательное)")],
        "KEY" => [CreateCombo("brand", "Производитель", true, false, "Logitech", "HP", "Dell", "Lenovo", "Cherry", "Keychron", "ASUS"), CreateCombo("switchType", "Тип переключателей", true, false, "Мембранная", "Ножничная", "Механическая", "Оптическая"), CreateCombo("formFactor", "Форм-фактор", true, false, "Полноразмерная (100%)", "TKL (80%)", "75%", "65%", "60%"), CreateCombo("connectivity", "Подключение", true, false, "Проводная (USB)", "Беспроводная (2.4 ГГц)", "Bluetooth", "Комбо (2.4 ГГц + BT)"), CreateCombo("layout", "Раскладка", true, false, "ANSI / RU", "ISO / RU"), CreateCombo("backlight", "Подсветка", true, false, "Нет", "Одноцветная", "RGB"), CreateCombo("protection", "Защита / корпус", true, false, "Базовая", "Влагозащита", "Металлический топ-плейт"), CreateFreeText("customName", "Название (необязательное)")],
        "CAC" => [CreateCombo("brand", "Производитель", true, false, "Casio", "Citizen", "Canon", "HP", "Braun"), CreateCombo("calcClass", "Класс", true, false, "Бухгалтерский / настольный", "Инженерный / научный", "Финансовый", "Карманный"), CreateCombo("digits", "Разрядность", true, false, "8 разрядов", "10 разрядов", "12 разрядов", "14 разрядов"), CreateCombo("power", "Питание", true, false, "Батарейка", "Солнечная + батарейка", "Аккумулятор"), CreateCombo("tapePrint", "Печать ленты", true, false, "Нет", "Да"), CreateFreeText("customName", "Название (необязательное)")],
        _ => []
    };

    private static (string Display, string Tags) ComposeEquipmentModel(string code, Func<string, string> get, Func<IEnumerable<string>, string> wrapTags)
    {
        var head = string.Join(" ", new[] { get("brand"), get("customName") }.Where(s => !string.IsNullOrEmpty(s)));
        var parts = code switch
        {
            "PRN-LAS" => new[] { head, get("tech"), get("colorMode"), get("paperFormat"), get("duplex"), get("connectivity"), get("speed") },
            "MFP" => new[] { head, get("tech"), get("paperFormat"), get("adf"), get("connectivity"), get("speed") },
            "SCN" => new[] { head, get("scanType"), get("paperFormat"), get("dpi"), get("duplex"), get("connectivity") },
            "PLT" => new[] { head, get("rollWidth"), get("inkType"), get("colors"), get("connectivity") },
            "MOU" => new[] { head, get("connectivity"), get("sensor"), get("dpi"), get("buttons"), get("handedness"), get("ergonomics"), get("weight") },
            "KEY" => new[] { head, get("switchType"), get("formFactor"), get("connectivity"), get("layout"), get("backlight"), get("protection") },
            "CAC" => new[] { head, get("calcClass"), get("digits"), get("power"), get("tapePrint") },
            _ => []
        };
        var tags = parts.Concat([get("brand"), get("customName")]).Where(s => !string.IsNullOrEmpty(s));
        return (string.Join(", ", parts.Where(s => !string.IsNullOrEmpty(s))), wrapTags(tags));
    }
}