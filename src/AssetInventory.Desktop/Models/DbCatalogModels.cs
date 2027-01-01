using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace AssetInventory.Desktop.Models;

public static class SpecQuantityParser
{
    private static readonly string[] Separators = [" ×", " x", "×", "x"];

    public static IReadOnlyDictionary<string, int> ParseMap(string? raw)
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(raw) || raw.Trim() is "—" or "-")
            return result;

        var tokens = raw.Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var token in tokens)
        {
            var (name, count) = ParseToken(token);
            if (string.IsNullOrWhiteSpace(name) || count <= 0)
                continue;

            var normalizedName = NormalizeKey(name);
            if (result.TryGetValue(normalizedName, out var existing))
                result[normalizedName] = Math.Max(existing, count);
            else
                result[normalizedName] = count;
        }

        return result;
    }

    public static (string Name, int Count) ParseToken(string token)
    {
        var trimmed = token.Trim();
        foreach (var sep in Separators)
        {
            var idx = trimmed.LastIndexOf(sep, StringComparison.OrdinalIgnoreCase);
            if (idx > 0)
            {
                var namePart = trimmed[..idx].Trim();
                var countPart = trimmed[(idx + sep.Length)..].Trim();
                if (!string.IsNullOrEmpty(namePart) &&
                    int.TryParse(countPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) &&
                    count > 0)
                {
                    return (namePart, count);
                }
            }
        }

        return (trimmed, 1);
    }

    public static string NormalizeKey(string name)
    {
        var cleaned = name.Trim();
        if (cleaned.StartsWith('[') && cleaned.EndsWith(']') && cleaned.Length > 2)
            cleaned = cleaned[1..^1].Trim();

        var upper = cleaned.ToUpperInvariant();
        if (upper is "DISPLAYPORT" or "DP") return "DP";
        if (upper is "DP 2.1" or "DISPLAYPORT 2.1") return "DP 2.1";
        if (upper is "MINI-DP" or "MINIDP" or "MINI DISPLAYPORT") return "Mini-DP";
        if (upper is "HDMI 2.1") return "HDMI 2.1";
        if (upper is "HDMI") return "HDMI";
        if (upper is "USB-C" or "USBC" or "TYPE-C") return "USB-C";
        if (upper is "DVI-D" or "DVI-I") return "DVI";

        if (upper.Contains("U.2") || upper.Contains("U.3"))
            return "U.2 / NVMe";
        if (upper.Contains("SATA"))
            return upper.Contains("M.2") ? "M.2 SATA" : "SATA III";
        if (upper.Contains("M.2"))
        {
            if (upper.Contains("5.0")) return "M.2 PCIe 5.0";
            if (upper.Contains("4.0")) return "M.2 PCIe 4.0";
            if (upper.Contains("3.0")) return "M.2 PCIe 3.0";
            return "M.2 NVMe";
        }

        return cleaned;
    }

    public static int GetCount(this IReadOnlyDictionary<string, int>? map, string key)
    {
        if (map is null || map.Count == 0)
            return 0;

        var norm = NormalizeKey(key);
        if (map.TryGetValue(norm, out var exact))
            return exact;

        return map
            .Where(kvp => NormalizeKey(kvp.Key).Equals(norm, StringComparison.OrdinalIgnoreCase))
            .Select(kvp => kvp.Value)
            .DefaultIfEmpty(0)
            .Max();
    }

    public static string FormatMap(IEnumerable<KeyValuePair<string, int>>? items)
    {
        if (items is null)
            return string.Empty;

        var parts = items
            .Where(kvp => !string.IsNullOrWhiteSpace(kvp.Key) && kvp.Value > 0)
            .Select(kvp => $"{kvp.Key.Trim()} ×{kvp.Value}");

        return string.Join(", ", parts);
    }
}

public sealed record EmployeeRecord(
    int Id,
    string AccountLogin,
    string FullName,
    string Department,
    string Building,
    string Room,
    string PcInventoryNumber,
    string MonitorInv,
    string KeyboardInv,
    string MouseInv)
{
    public string DisplayTitle => $"{FullName} ({AccountLogin}) — {Building}, {Room}";
}

public sealed record LocationRecord(int Id, string Department, string Building, string Room)
{
    public string DisplayTitle => $"{Building} · {Room} ({Department})";
}

public sealed record MotherboardSpec(
    int Id,
    string ModelName,
    string Platform,
    string Socket,
    string Chipset,
    string BiosType,
    string MemoryType,
    string FormFactor = "mATX",
    int MemorySlots = 4,
    string StorageInterfaces = "M.2 ×1, SATA III ×2",
    string NetworkSpec = "1GbE",
    string PciSlots = "PCIe 4.0 x16 ×1, PCIe 3.0 x1 ×1")
{
    public IReadOnlyDictionary<string, int> ParsedStorageInterfaces => SpecQuantityParser.ParseMap(StorageInterfaces);
    public int GetStorageInterfaceCount(string iface) => ParsedStorageInterfaces.GetCount(iface);
    public IReadOnlyDictionary<string, int> ParsedPciSlots => SpecQuantityParser.ParseMap(PciSlots);
    public int GetPciSlotCount(string slotName) => ParsedPciSlots.GetCount(slotName);
    public string DisplayName => $"{ModelName} [{Platform}, {Socket}, {Chipset}, {FormFactor}, {MemoryType}]";
}

public sealed record ProcessorSpec(
    int Id,
    string ModelName,
    string Manufacturer,
    string Socket,
    string CoresThreads,
    string ClockSpeed,
    string SupportedChipsets,
    int TdpWatts = 65,
    string IntegratedGraphics = "Есть",
    string Architecture = "")
{
    public string DisplayName => string.IsNullOrWhiteSpace(Architecture)
        ? $"{ModelName} [{Manufacturer}, {Socket}, {CoresThreads}, {ClockSpeed}, {TdpWatts}Вт]"
        : $"{ModelName} [{Manufacturer}, {Architecture}, {Socket}, {CoresThreads}, {ClockSpeed}, {TdpWatts}Вт]";
}

public sealed record GraphicsCardSpec(
    int Id,
    string Vendor,
    string ModelName,
    string MemorySize,
    int ReleaseYear,
    string SerialNumber,
    string MemoryType = "GDDR6",
    string BusWidth = "128-bit",
    string PciInterface = "PCIe 4.0 x16",
    string VideoPorts = "HDMI ×2, DisplayPort ×1",
    int RecommendedPsuWatts = 550)
{
    public IReadOnlyDictionary<string, int> ParsedVideoPorts => SpecQuantityParser.ParseMap(VideoPorts);
    public int GetPortCount(string portName) => ParsedVideoPorts.GetCount(portName);
    public bool SupportsPorts(IReadOnlyDictionary<string, int> requiredPorts) =>
        requiredPorts.All(req => GetPortCount(req.Key) >= req.Value);

    public string DisplayName => $"{ModelName} [{Vendor}, {MemorySize} {MemoryType}, {PciInterface}, {ReleaseYear}, S/N: {SerialNumber}]";
}

public sealed record MemoryModuleSpec(
    int Id,
    string ModelName,
    string Capacity,
    string MemoryType,
    string Frequency,
    string FormFactor = "DIMM",
    string EccSupport = "Non-ECC")
{
    public string DisplayName => $"{ModelName} [{Capacity}, {MemoryType}, {Frequency}, {FormFactor}]";
}

public sealed record StorageDriveSpec(
    int Id,
    string ModelName,
    string Capacity,
    int ReleaseYear,
    string DriveType,
    string FormFactorInterface,
    string Speed,
    int EnduranceTbw = 300)
{
    public string DisplayName => $"{ModelName} [{Capacity}, {DriveType}, {FormFactorInterface}, {Speed}, {EnduranceTbw} TBW]";
}

public sealed record PowerSupplySpec(
    int Id,
    string ModelName,
    string Wattage,
    string Certificate,
    string FormFactor = "ATX",
    string AtxStandard = "ATX 3.0",
    string Modularity = "Полумодульный")
{
    public string DisplayName => string.IsNullOrWhiteSpace(Certificate)
        ? $"{ModelName} [{Wattage}, {FormFactor}]"
        : $"{ModelName} [{Wattage}, {Certificate}, {FormFactor}]";
}

public sealed record MonitorSpecRow(
    int Id,
    string ModelName,
    int ReleaseYear,
    string Diagonal,
    string Resolution,
    string PanelType,
    string RefreshRate,
    string VideoPorts,
    string AspectRatio = "16:9",
    string Ergonomics = "Наклон")
{
    public IReadOnlyDictionary<string, int> ParsedVideoPorts => SpecQuantityParser.ParseMap(VideoPorts);
    public int GetPortCount(string portName) => ParsedVideoPorts.GetCount(portName);
    public string DisplayName => $"{ModelName} [{Diagonal}, {Resolution}, {PanelType}, {RefreshRate}]";
}

public sealed record MouseSpecRow(int Id, string ModelName, int ReleaseYear, string SensorType, string MaxDpi, string ConnectionType, int WeightGrams = 85)
{
    public string DisplayName => $"{ModelName} [{SensorType}, {MaxDpi}, {ConnectionType}, {WeightGrams}г]";
}

public sealed record KeyboardSpecRow(int Id, string ModelName, int ReleaseYear, string SwitchType, string FormFactor, string ConnectionType, string Protection = "Базовая")
{
    public string DisplayName => $"{ModelName} [{SwitchType}, {FormFactor}, {ConnectionType}]";
}

public sealed record ModelCriteriaRow(int Id, string TemplateCode, string ModelName, int ReleaseYear, string CriteriaSummary, string Notes);

public sealed class DocumentComponentEntry
{
    public string Code { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string ModelName { get; init; } = string.Empty;
    public int ReleaseYear { get; init; }
    public IReadOnlyDictionary<string, string> Criteria { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyDictionary<string, int> VideoPorts { get; init; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

    public string DisplayName => string.IsNullOrWhiteSpace(Title) ? ModelName : Title;

    public string GetCriterion(string key) =>
        Criteria.TryGetValue(key, out var val) ? val : string.Empty;
}

public enum CompatibilitySeverity
{
    Ok,
    Warning,
    Error
}

public sealed record CompatibilityCheckLine(
    string Pair,
    CompatibilitySeverity Severity,
    string StatusText,
    string Details);

public sealed record MatrixCompatibilityReport(
    bool IsValidForAssembly,
    string Summary,
    IReadOnlyList<CompatibilityCheckLine> Lines);

public sealed record BoardPciSlotDescriptor(
    int Index,
    string BusType,
    string Label);

public sealed record BoardStorageSlotDescriptor(
    int Index,
    string InterfaceType,
    string Label);

public sealed record GpuPortMonitorBinding(
    int GpuSlotIndex,
    string GpuDisplayName,
    string PortName,
    int PortIndex,
    DocumentComponentEntry? Monitor);

public sealed class DbCatalogSnapshot
{
    public List<LocationRecord> Locations { get; init; } = [];
    public List<EmployeeRecord> Employees { get; init; } = [];
    public List<MotherboardSpec> Motherboards { get; init; } = [];
    public List<ProcessorSpec> Processors { get; init; } = [];
    public List<GraphicsCardSpec> GraphicsCards { get; init; } = [];
    public List<MemoryModuleSpec> MemoryModules { get; init; } = [];
    public List<StorageDriveSpec> StorageDrives { get; init; } = [];
    public List<PowerSupplySpec> PowerSupplies { get; init; } = [];
    public List<MonitorSpecRow> Monitors { get; init; } = [];
    public List<MouseSpecRow> Mice { get; init; } = [];
    public List<KeyboardSpecRow> Keyboards { get; init; } = [];
    public List<ModelCriteriaRow> TemplateModels { get; init; } = [];
    public Dictionary<string, List<string>> ModelsByTemplateCode { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public static class MatrixPcCompatibilityValidator
{
    private static readonly string[] KnownChipsets =
    [
        "Z890", "B860", "H810", "Z790", "B760", "H610", "Z690", "B660", "Z590", "B560",
        "Z490", "B460", "H410", "Z390", "Z370", "B365", "H310", "Z270", "B250", "Z170",
        "B150", "H110", "Z97", "B85", "H81", "Z77", "B75", "H61", "Z68", "X48", "X38",
        "P45", "P35", "G41", "G31",
        "X870E", "X870", "B850", "B840", "X670E", "X670", "B650E", "B650", "A620",
        "X570", "B550", "A520", "X470", "B450", "X370", "B350", "A320",
        "990FX", "970", "760G"
    ];

    public static int ExtractBoardMemorySlots(DocumentComponentEntry? board)
    {
        if (board is null) return 4;
        var raw = board.GetCriterion("memorySlots");
        var match = Regex.Match(raw, @"\d+");
        if (match.Success && int.TryParse(match.Value, out var count) && count > 0)
            return count;

        var titleMatch = Regex.Match($"{board.Title} {board.ModelName}", @"(\d+)\s*слот", RegexOptions.IgnoreCase);
        return titleMatch.Success && int.TryParse(titleMatch.Groups[1].Value, out var tCount) && tCount > 0 ? tCount : 4;
    }

    public static Dictionary<string, int> ExtractBoardStorageSlotsMap(DocumentComponentEntry? board)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (board is null) return map;

        var raw = FirstNonEmpty(board.GetCriterion("storageIfaces"), board.GetCriterion("storageInterfaces"));
        if (!string.IsNullOrWhiteSpace(raw) && raw.Trim() != "—")
        {
            foreach (var kvp in SpecQuantityParser.ParseMap(raw))
            {
                var key = SpecQuantityParser.NormalizeKey(kvp.Key);
                map[key] = map.TryGetValue(key, out var existing) ? Math.Max(existing, kvp.Value) : kvp.Value;
            }
        }

        var combined = $"{board.Title} {board.ModelName}";
        foreach (Match m in Regex.Matches(combined, @"\bM\.2\s*(?:PCIe\s*\d+\.\d+|NVMe|SATA)?\b|\bSATA\s*(?:III|II|3|2)?\b|\bU\.[23]\b", RegexOptions.IgnoreCase))
        {
            var key = SpecQuantityParser.NormalizeKey(m.Value);
            if (!map.ContainsKey(key))
                map[key] = 1;
        }

        return map;
    }

    public static IReadOnlyList<BoardStorageSlotDescriptor> ExtractBoardStorageSlotList(DocumentComponentEntry? board)
    {
        var map = ExtractBoardStorageSlotsMap(board);
        var result = new List<BoardStorageSlotDescriptor>();
        var idx = 0;

        foreach (var kvp in map)
        {
            var qty = Math.Clamp(kvp.Value, 1, 12);
            for (var n = 1; n <= qty; n++)
            {
                idx++;
                result.Add(new BoardStorageSlotDescriptor(
                    Index: idx,
                    InterfaceType: kvp.Key,
                    Label: $"STO #{idx} · {kvp.Key} (разъём {n}/{qty})"));
            }
        }

        if (result.Count == 0)
        {
            result.Add(new BoardStorageSlotDescriptor(1, "M.2 NVMe", "STO #1 · M.2 NVMe"));
            result.Add(new BoardStorageSlotDescriptor(2, "SATA III", "STO #2 · SATA III"));
        }

        return result;
    }

    public static string ExtractStorageInterface(DocumentComponentEntry? storage)
    {
        if (storage is null) return string.Empty;
        var raw = FirstNonEmpty(storage.GetCriterion("iface"), storage.GetCriterion("storageInterface"));
        if (!string.IsNullOrWhiteSpace(raw))
            return SpecQuantityParser.NormalizeKey(raw);

        var combined = $"{storage.Title} {storage.ModelName}";
        var match = Regex.Match(combined, @"\bU\.[23]\s*/?\s*NVMe\b|\bM\.2\s*NVMe\s*PCIe\s*\d+\.\d+\b|\bM\.2\s*SATA\b|\bM\.2\s*NVMe\b|\bSATA\s*III\b|\bSATA\b", RegexOptions.IgnoreCase);
        return match.Success ? SpecQuantityParser.NormalizeKey(match.Value) : string.Empty;
    }

    public static bool IsStorageCompatibleWithSlot(string? slotInterface, DocumentComponentEntry? storage)
    {
        if (string.IsNullOrWhiteSpace(slotInterface) || storage is null) return true;
        var driveIface = ExtractStorageInterface(storage);
        if (string.IsNullOrWhiteSpace(driveIface)) return true;
        return TryCheckStorageCompatibility(slotInterface, driveIface, out _);
    }

    public static bool TryCheckStorageCompatibility(string slotInterface, string driveInterface, out string reason)
    {
        var slotNorm = SpecQuantityParser.NormalizeKey(slotInterface).ToUpperInvariant();
        var driveNorm = SpecQuantityParser.NormalizeKey(driveInterface).ToUpperInvariant();

        var slotIsU2 = slotNorm.Contains("U.2") || slotNorm.Contains("U.3");
        var driveIsU2 = driveNorm.Contains("U.2") || driveNorm.Contains("U.3");
        if (driveIsU2 != slotIsU2)
        {
            reason = $"Накопитель {driveInterface} не подходит для разъёма {slotInterface} (требуется U.2/U.3).";
            return false;
        }

        var slotIsSataOnly = slotNorm is "SATA III" or "SATA";
        var driveIsSata = driveNorm.Contains("SATA");
        var driveIsM2 = driveNorm.Contains("M.2");
        var driveIsNvme = driveNorm.Contains("NVME") || driveNorm.Contains("PCIE");

        if (slotIsSataOnly)
        {
            if (driveIsM2 || driveIsNvme)
            {
                reason = $"Накопитель {driveInterface} несовместим с разъёмом {slotInterface}.";
                return false;
            }
            reason = $"Совместимо ({driveInterface} ↔ {slotInterface}).";
            return true;
        }

        if (slotNorm == "M.2 SATA")
        {
            if (driveIsNvme && !driveIsSata)
            {
                reason = $"NVMe-накопитель {driveInterface} не поддерживается слотом {slotInterface}.";
                return false;
            }
            reason = $"Совместимо ({driveInterface} ↔ {slotInterface}).";
            return true;
        }

        if (slotNorm.StartsWith("M.2"))
        {
            if (driveIsSata && !driveNorm.Contains("M.2"))
            {
                reason = $"2.5\"/3.5\" накопитель {driveInterface} не устанавливается в слот {slotInterface}.";
                return false;
            }

            var slotGen = ExtractStoragePcieGen(slotNorm);
            var driveGen = ExtractStoragePcieGen(driveNorm);
            if (slotGen > 0 && driveGen > 0 && driveGen > slotGen)
            {
                reason = $"Накопитель {driveInterface} (PCIe {driveGen}.0) выше поколения слота {slotInterface} (PCIe {slotGen}.0).";
                return false;
            }

            reason = $"Совместимо ({driveInterface} ↔ {slotInterface}).";
            return true;
        }

        reason = $"Совместимо ({driveInterface} ↔ {slotInterface}).";
        return true;
    }

    private static int ExtractStoragePcieGen(string spec)
    {
        var m = Regex.Match(spec, @"(?:PCIE|GEN)\s*(\d+)(?:\.\d+)?", RegexOptions.IgnoreCase);
        return m.Success && int.TryParse(m.Groups[1].Value, out var gen) ? gen : 0;
    }

    public static Dictionary<string, int> ExtractBoardPciSlotsMap(DocumentComponentEntry? board)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (board is null) return map;

        var raw = board.GetCriterion("pciSlots");
        if (!string.IsNullOrWhiteSpace(raw) && raw.Trim() != "—")
        {
            foreach (var kvp in SpecQuantityParser.ParseMap(raw))
            {
                var key = SpecQuantityParser.NormalizeKey(kvp.Key);
                map[key] = map.TryGetValue(key, out var existing) ? Math.Max(existing, kvp.Value) : kvp.Value;
            }
        }

        var combined = $"{board.Title} {board.ModelName}";
        foreach (Match m in Regex.Matches(combined, @"\bPCIe\s*\d+(?:\.\d+)?\s*x\d+\b|\bPCIe\s*x\d+\b|\bAGP\s*8x\b|\bPCI\b", RegexOptions.IgnoreCase))
        {
            var key = SpecQuantityParser.NormalizeKey(m.Value);
            if (!map.ContainsKey(key))
                map[key] = 1;
        }

        return map;
    }

    public static IReadOnlyList<BoardPciSlotDescriptor> ExtractBoardPciSlotList(DocumentComponentEntry? board)
    {
        var map = ExtractBoardPciSlotsMap(board);
        var result = new List<BoardPciSlotDescriptor>();
        var idx = 0;

        foreach (var kvp in map)
        {
            var qty = Math.Clamp(kvp.Value, 1, 8);
            for (var n = 1; n <= qty; n++)
            {
                idx++;
                result.Add(new BoardPciSlotDescriptor(
                    Index: idx,
                    BusType: kvp.Key,
                    Label: $"PCI #{idx} · {kvp.Key} (слот {n}/{qty})"));
            }
        }

        if (result.Count == 0)
        {
            result.Add(new BoardPciSlotDescriptor(1, "PCIe x16", "PCI #1 · PCIe x16"));
        }

        return result;
    }

    public static string ExtractGpuPciInterface(DocumentComponentEntry? gpu)
    {
        if (gpu is null) return string.Empty;
        var raw = FirstNonEmpty(gpu.GetCriterion("pciInterface"), gpu.GetCriterion("pci"));
        if (!string.IsNullOrWhiteSpace(raw)) return raw;
        var combined = $"{gpu.Title} {gpu.ModelName}";
        var match = Regex.Match(combined, @"\bPCIe\s*\d+(?:\.\d+)?\s*x\d+\b|\bPCIe\s*x\d+\b|\bAGP\s*8x\b|\bPCI\b", RegexOptions.IgnoreCase);
        return match.Success ? match.Value : string.Empty;
    }

    public static bool IsGpuCompatibleWithSlot(string? slotBusType, DocumentComponentEntry? gpu)
    {
        if (string.IsNullOrWhiteSpace(slotBusType) || gpu is null) return true;
        var gpuBus = ExtractGpuPciInterface(gpu);
        if (string.IsNullOrWhiteSpace(gpuBus)) return true;
        return TryCheckPciCompatibility([slotBusType], gpuBus, out _);
    }

    public static bool IsGpuCompatibleWithBoardSlots(DocumentComponentEntry? board, DocumentComponentEntry? gpu)
    {
        if (board is null || gpu is null) return true;
        var map = ExtractBoardPciSlotsMap(board);
        if (map.Count == 0) return true;
        var bus = ExtractGpuPciInterface(gpu);
        if (string.IsNullOrWhiteSpace(bus)) return true;
        return TryCheckPciCompatibility(map.Keys.ToList(), bus, out _);
    }

    public static IReadOnlyDictionary<string, int> ExtractGpuPortsMap(DocumentComponentEntry? gpu)
    {
        if (gpu is null)
            return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        if (gpu.VideoPorts.Count > 0)
            return new Dictionary<string, int>(gpu.VideoPorts, StringComparer.OrdinalIgnoreCase);

        var raw = FirstNonEmpty(gpu.GetCriterion("ports"), gpu.GetCriterion("videoPorts"));
        return SpecQuantityParser.ParseMap(raw);
    }

    public static IReadOnlyDictionary<string, int> ExtractMonitorPortsMap(DocumentComponentEntry? monitor)
    {
        if (monitor is null)
            return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        if (monitor.VideoPorts.Count > 0)
            return new Dictionary<string, int>(monitor.VideoPorts, StringComparer.OrdinalIgnoreCase);

        var raw = FirstNonEmpty(monitor.GetCriterion("ports"), monitor.GetCriterion("videoPorts"));
        return SpecQuantityParser.ParseMap(raw);
    }

    public static bool IsMonitorCompatibleWithPort(string? portName, DocumentComponentEntry? monitor)
    {
        if (string.IsNullOrWhiteSpace(portName) || monitor is null) return true;
        var monPorts = ExtractMonitorPortsMap(monitor);
        if (monPorts.Count == 0) return true;

        var normPort = SpecQuantityParser.NormalizeKey(portName);
        return monPorts.Keys.Any(m => SpecQuantityParser.NormalizeKey(m).Equals(normPort, StringComparison.OrdinalIgnoreCase));
    }

    public static MatrixCompatibilityReport ValidateFromDocuments(
        DocumentComponentEntry? board,
        DocumentComponentEntry? cpu,
        DocumentComponentEntry? ram,
        DocumentComponentEntry? psu,
        DocumentComponentEntry? gpu,
        DocumentComponentEntry? storage,
        DocumentComponentEntry? monitor,
        DocumentComponentEntry? mouse,
        DocumentComponentEntry? keyboard,
        DocumentComponentEntry? os,
        IReadOnlyList<DocumentComponentEntry>? rams = null,
        IReadOnlyList<DocumentComponentEntry>? gpus = null,
        IReadOnlyList<int>? gpuPciCounts = null,
        IReadOnlyList<GpuPortMonitorBinding>? portBindings = null,
        IReadOnlyList<string>? gpuSlotBusTypes = null,
        IReadOnlyList<DocumentComponentEntry>? storages = null,
        IReadOnlyList<string>? storageSlotInterfaces = null)
    {
        var activeRams = rams?.Where(r => r is not null).ToList()
            ?? (ram is not null ? [ram] : []);
        var activeGpus = gpus?.Where(g => g is not null).ToList()
            ?? (gpu is not null ? [gpu] : []);
        var activeStorages = storages?.Where(s => s is not null).ToList()
            ?? (storage is not null ? [storage] : []);

        var lines = new List<CompatibilityCheckLine>();
        var hasError = false;

        if (board is null || cpu is null || activeRams.Count == 0 || psu is null)
        {
            hasError = true;
            lines.Add(new CompatibilityCheckLine(
                "Обязательный состав",
                CompatibilitySeverity.Error,
                "Ошибка",
                "Для сборки ПК из «Акты и ревизия» обязательны: Материнская плата (MOT), Процессор (CPU), ОЗУ (RAM ×1+), Блок питания (PSU)."));
        }

        // 1. Материнская плата <-> Процессор
        if (board is not null && cpu is not null)
        {
            var boardCpuError = false;

            var boardPlatform = FirstNonEmpty(board.GetCriterion("platform"), ExtractToken(board.DisplayName, "Intel", "AMD"));
            var cpuVendor = FirstNonEmpty(cpu.GetCriterion("vendor"), ExtractToken(cpu.DisplayName, "Intel", "AMD"));
            if (!string.IsNullOrWhiteSpace(boardPlatform) && !string.IsNullOrWhiteSpace(cpuVendor) &&
                !string.Equals(boardPlatform, cpuVendor, StringComparison.OrdinalIgnoreCase))
            {
                hasError = true;
                boardCpuError = true;
                lines.Add(new CompatibilityCheckLine("MOT ↔ CPU", CompatibilitySeverity.Error, "Несовместимо",
                    $"Платформа платы {boardPlatform} не совпадает с производителем CPU {cpuVendor}."));
            }

            var boardSocket = FirstNonEmpty(board.GetCriterion("socket"), ExtractSocket(board.DisplayName));
            var cpuSocket = FirstNonEmpty(cpu.GetCriterion("socket"), ExtractSocket(cpu.DisplayName));
            if (!string.IsNullOrWhiteSpace(boardSocket) && !string.IsNullOrWhiteSpace(cpuSocket) &&
                !string.Equals(boardSocket, cpuSocket, StringComparison.OrdinalIgnoreCase))
            {
                hasError = true;
                boardCpuError = true;
                lines.Add(new CompatibilityCheckLine("MOT ↔ CPU (сокет)", CompatibilitySeverity.Error, "Несовместимо",
                    $"Сокет платы {boardSocket} не подходит для CPU {cpuSocket}."));
            }

            var boardChipset = FirstNonEmpty(board.GetCriterion("chipset"), ExtractChipset(board.DisplayName));
            var cpuChipsetsRaw = cpu.GetCriterion("chipsets");
            if (!string.IsNullOrWhiteSpace(boardChipset) && !string.IsNullOrWhiteSpace(cpuChipsetsRaw))
            {
                var supported = cpuChipsetsRaw
                    .Split([',', ';', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(token => SpecQuantityParser.ParseToken(token).Name)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .ToArray();

                if (supported.Length > 0 && !supported.Any(c => c.Equals(boardChipset, StringComparison.OrdinalIgnoreCase)))
                {
                    hasError = true;
                    boardCpuError = true;
                    lines.Add(new CompatibilityCheckLine("MOT ↔ CPU (чипсет)", CompatibilitySeverity.Error, "Несовместимо",
                        $"Чипсет {boardChipset} не входит в список поддерживаемых CPU ({cpuChipsetsRaw})."));
                }
            }

            if (!boardCpuError)
            {
                lines.Add(new CompatibilityCheckLine("MOT ↔ CPU", CompatibilitySeverity.Ok, "Совместимо",
                    "Платформа, разъём и набор микросхем согласованы."));
            }
        }

        // 2. Материнская плата <-> ОЗУ
        if (board is not null && activeRams.Count > 0)
        {
            var maxSlots = ExtractBoardMemorySlots(board);
            if (activeRams.Count > maxSlots)
            {
                hasError = true;
                lines.Add(new CompatibilityCheckLine("MOT ↔ RAM (слоты)", CompatibilitySeverity.Error, "Превышен лимит",
                    $"Выбрано модулей ОЗУ: {activeRams.Count}, а слотов на материнской плате: {maxSlots}."));
            }

            var boardDdrRaw = FirstNonEmpty(board.GetCriterion("ddr"), ExtractDdr(board.DisplayName));
            var boardDdr = ExtractDdr(boardDdrRaw);
            if (string.IsNullOrWhiteSpace(boardDdr)) boardDdr = boardDdrRaw;
            var ramError = false;

            for (var i = 0; i < activeRams.Count; i++)
            {
                var r = activeRams[i];
                var ramFormFactor = FirstNonEmpty(r.GetCriterion("formFactor"), ExtractMemoryFormFactor(r.DisplayName));
                var ramCorpus = $"{r.GetCriterion("formFactor")} {r.Title} {r.ModelName}";
                if (IsSoDimm(ramCorpus))
                {
                    hasError = true;
                    ramError = true;
                    lines.Add(new CompatibilityCheckLine($"MOT ↔ RAM #{i + 1}", CompatibilitySeverity.Error, "Несовместимо",
                        $"Память SO-DIMM ({(string.IsNullOrWhiteSpace(ramFormFactor) ? r.DisplayName : ramFormFactor)}) не допускается для сборки ПК."));
                }

                var ramDdrRaw = FirstNonEmpty(r.GetCriterion("ddr"), ExtractDdr(r.DisplayName));
                var ramDdr = ExtractDdr(ramDdrRaw);
                if (string.IsNullOrWhiteSpace(ramDdr)) ramDdr = ramDdrRaw;
                if (!string.IsNullOrWhiteSpace(boardDdr) && !string.IsNullOrWhiteSpace(ramDdr) &&
                    !string.Equals(boardDdr, ramDdr, StringComparison.OrdinalIgnoreCase))
                {
                    hasError = true;
                    ramError = true;
                    lines.Add(new CompatibilityCheckLine($"MOT ↔ RAM #{i + 1}", CompatibilitySeverity.Error, "Несовместимо",
                        $"Тип памяти платы {boardDdr} не совпадает с ОЗУ #{i + 1} ({ramDdr})."));
                }
            }

            if (!ramError && activeRams.Count <= maxSlots)
            {
                lines.Add(new CompatibilityCheckLine("MOT ↔ RAM", CompatibilitySeverity.Ok, "Совместимо",
                    $"Занято слотов: {activeRams.Count} из {maxSlots}; тип памяти и форм-фактор согласованы."));
            }
        }

        // 2.5. Материнская плата <-> Накопители по разъёмам и типам
        if (board is not null && activeStorages.Count > 0)
        {
            var boardStorageSlots = ExtractBoardStorageSlotList(board);
            var stoErrors = false;

            if (activeStorages.Count > boardStorageSlots.Count)
            {
                hasError = true;
                stoErrors = true;
                lines.Add(new CompatibilityCheckLine("MOT ↔ STO (слоты)", CompatibilitySeverity.Error, "Превышен лимит",
                    $"Выбрано накопителей: {activeStorages.Count}, а разъёмов на плате: {boardStorageSlots.Count}."));
            }

            for (var i = 0; i < activeStorages.Count; i++)
            {
                var st = activeStorages[i];
                var driveIface = ExtractStorageInterface(st);
                var slotIface = (storageSlotInterfaces is not null && i < storageSlotInterfaces.Count)
                    ? storageSlotInterfaces[i]
                    : (i < boardStorageSlots.Count ? boardStorageSlots[i].InterfaceType : string.Empty);

                if (!string.IsNullOrWhiteSpace(slotIface) && !string.IsNullOrWhiteSpace(driveIface) &&
                    !TryCheckStorageCompatibility(slotIface, driveIface, out var stoReason))
                {
                    hasError = true;
                    stoErrors = true;
                    lines.Add(new CompatibilityCheckLine($"STO #{i + 1} ↔ MOT", CompatibilitySeverity.Error, "Несовместимо", stoReason));
                }
            }

            if (!stoErrors)
            {
                lines.Add(new CompatibilityCheckLine("MOT ↔ STO", CompatibilitySeverity.Ok, "Совместимо",
                    $"Накопителей установлено: {activeStorages.Count} (разъёмов на плате: {boardStorageSlots.Count})."));
            }
        }

        // 3. Блок питания <-> Материнская плата
        if (board is not null && psu is not null)
        {
            var boardFf = FirstNonEmpty(board.GetCriterion("formFactor"), ExtractFormFactor(board.DisplayName));
            var psuFf = FirstNonEmpty(psu.GetCriterion("formFactor"), ExtractFormFactor(psu.DisplayName));
            if (!string.IsNullOrWhiteSpace(boardFf) && !string.IsNullOrWhiteSpace(psuFf) &&
                !string.Equals(boardFf, psuFf, StringComparison.OrdinalIgnoreCase) &&
                !psuFf.Equals("ATX", StringComparison.OrdinalIgnoreCase))
            {
                hasError = true;
                lines.Add(new CompatibilityCheckLine("PSU ↔ MOT", CompatibilitySeverity.Error, "Несовместимо",
                    $"Форм-фактор БП {psuFf} не подходит для платы {boardFf}."));
            }

            var psuWatts = ParseWatts(FirstNonEmpty(psu.GetCriterion("watts"), psu.DisplayName));
            if (psuWatts > 0 && psuWatts < 350)
            {
                hasError = true;
                lines.Add(new CompatibilityCheckLine("PSU (мощность)", CompatibilitySeverity.Error, "Несовместимо",
                    $"Мощность БП {psuWatts} Вт ниже порога 350 Вт."));
            }
            else if (psuWatts >= 350)
            {
                lines.Add(new CompatibilityCheckLine("PSU ↔ MOT", CompatibilitySeverity.Ok, "Совместимо",
                    $"Форм-фактор и мощность БП ({psuWatts} Вт >= 350 Вт) в норме."));
            }
        }

        // 3.5. Материнская плата <-> Видеокарты по каждому PCI-слоту
        if (board is not null && activeGpus.Count > 0)
        {
            var boardPciSlots = ExtractBoardPciSlotList(board);
            var gpuBusErrors = false;

            for (var i = 0; i < activeGpus.Count; i++)
            {
                var g = activeGpus[i];
                var gpuBus = ExtractGpuPciInterface(g);
                var slotBus = (gpuSlotBusTypes is not null && i < gpuSlotBusTypes.Count)
                    ? gpuSlotBusTypes[i]
                    : (i < boardPciSlots.Count ? boardPciSlots[i].BusType : string.Empty);

                if (string.IsNullOrWhiteSpace(gpuBus))
                {
                    lines.Add(new CompatibilityCheckLine($"PCI #{i + 1} ↔ GPU", CompatibilitySeverity.Warning, "Не проверено",
                        $"В карточке видеокарты не указан интерфейс PCI/PCIe (слот: {slotBus})."));
                }
                else if (!string.IsNullOrWhiteSpace(slotBus) && !TryCheckPciCompatibility([slotBus], gpuBus, out var pciReason))
                {
                    hasError = true;
                    gpuBusErrors = true;
                    lines.Add(new CompatibilityCheckLine($"PCI #{i + 1} ↔ GPU", CompatibilitySeverity.Error, "Несовместимо", pciReason));
                }
            }

            if (!gpuBusErrors)
            {
                lines.Add(new CompatibilityCheckLine("MOT ↔ GPU (PCI)", CompatibilitySeverity.Ok, "Совместимо",
                    $"Видеокарт установлено: {activeGpus.Count} (слотов на плате: {boardPciSlots.Count})."));
            }
        }

        // 4. Видеопорты видеокарт <-> Подключённые мониторы
        var activeBindings = portBindings?.Where(b => b.Monitor is not null).ToList() ?? [];
        if (activeBindings.Count > 0)
        {
            var bindingErrors = false;
            foreach (var binding in activeBindings)
            {
                if (!IsMonitorCompatibleWithPort(binding.PortName, binding.Monitor))
                {
                    hasError = true;
                    bindingErrors = true;
                    var monPorts = string.Join(", ", ExtractMonitorPortsMap(binding.Monitor!).Keys);
                    lines.Add(new CompatibilityCheckLine(
                        $"PCI#{binding.GpuSlotIndex} {binding.PortName}#{binding.PortIndex} ↔ MON",
                        CompatibilitySeverity.Error,
                        "Несовместимо",
                        $"Монитор «{binding.Monitor!.DisplayName}» ({monPorts}) не поддерживает порт {binding.PortName}."));
                }
            }

            if (!bindingErrors)
            {
                lines.Add(new CompatibilityCheckLine("GPU порты ↔ MON", CompatibilitySeverity.Ok, "Совместимо",
                    $"Подключено мониторов по портам: {activeBindings.Count}."));
            }
        }
        else
        {
            var primaryGpu = activeGpus.FirstOrDefault();
            if (primaryGpu is not null && monitor is not null)
            {
                var gpuPorts = ExtractGpuPortsMap(primaryGpu);
                var monPorts = ExtractMonitorPortsMap(monitor);
                if (gpuPorts.Count > 0 && monPorts.Count > 0)
                {
                    var common = gpuPorts.Keys
                        .Where(g => monPorts.Keys.Any(m => SpecQuantityParser.NormalizeKey(m).Equals(SpecQuantityParser.NormalizeKey(g), StringComparison.OrdinalIgnoreCase)))
                        .ToList();

                    if (common.Count == 0)
                    {
                        hasError = true;
                        lines.Add(new CompatibilityCheckLine("GPU ↔ MON", CompatibilitySeverity.Error, "Несовместимо",
                            "Нет общих видеоразъёмов между видеокартами и монитором."));
                    }
                    else
                    {
                        lines.Add(new CompatibilityCheckLine("GPU ↔ MON", CompatibilitySeverity.Ok, "Совместимо",
                            $"Общие порты: {string.Join(", ", common)}."));
                    }
                }
            }
        }

        // 5. Предупреждения матрицы и проверка BIOS/UEFI <-> ОС
        if (activeGpus.Count > 0 && psu is not null)
        {
            var maxRecWatts = activeGpus
                .Select(g => ParseWatts(FirstNonEmpty(g.GetCriterion("requiredPsu"), g.DisplayName)))
                .DefaultIfEmpty(0)
                .Max();
            var psuWatts = ParseWatts(FirstNonEmpty(psu.GetCriterion("watts"), psu.DisplayName));
            if (maxRecWatts > 0 && psuWatts > 0 && psuWatts < maxRecWatts)
            {
                lines.Add(new CompatibilityCheckLine("GPU ↔ PSU", CompatibilitySeverity.Warning, "Предупреждение",
                    $"Рекомендуемый БП для GPU {maxRecWatts} Вт, выбран {psuWatts} Вт."));
            }
        }

        if (board is not null && os is not null)
        {
            var biosType = FirstNonEmpty(board.GetCriterion("bios"), ExtractBiosType(board.DisplayName));
            var osText = $"{os.GetCriterion("osFamily")} {os.GetCriterion("edition")} {os.DisplayName}".Trim();
            var osArch = os.GetCriterion("arch");

            var biosCheck = EvaluateBiosAndOs(biosType, osText);
            if (biosCheck.Severity == CompatibilitySeverity.Error)
                hasError = true;

            var archSuffix = string.IsNullOrWhiteSpace(osArch) ? string.Empty : $" Разрядность ОС: {osArch}.";
            lines.Add(new CompatibilityCheckLine("MOT ↔ OS", biosCheck.Severity, biosCheck.StatusText, biosCheck.Details + archSuffix));
        }

        if (cpu is not null && os is not null)
            lines.Add(new CompatibilityCheckLine("CPU ↔ OS", CompatibilitySeverity.Warning, "Матрица (ручная)", "Совместимость архитектуры по матрице помечена как неблокирующая."));

        if (activeGpus.Count > 0 && os is not null)
            lines.Add(new CompatibilityCheckLine("GPU ↔ OS", CompatibilitySeverity.Warning, "Матрица (ручная)", "Поддержка драйверов и вывод до загрузки драйвера по матрице не блокируют сборку."));

        if (activeStorages.Count > 0 && os is not null)
            lines.Add(new CompatibilityCheckLine("STO ↔ OS", CompatibilitySeverity.Warning, "Матрица (ручная)", "Файловая система и загрузочный раздел по матрице не блокируют сборку."));

        if (mouse is not null || keyboard is not null)
            lines.Add(new CompatibilityCheckLine("MOU/KEY ↔ MOT", CompatibilitySeverity.Warning, "Матрица (ручная)", "Интерфейс подключения периферии по матрице не блокирует сборку."));

        var summary = hasError
            ? "Обнаружены ошибки совместимости по матрице."
            : lines.Any(l => l.Severity == CompatibilitySeverity.Warning)
                ? "Совместимо с оговорками по матрице."
                : "Совместимо по матрице.";

        return new MatrixCompatibilityReport(!hasError, summary, lines);
    }

    private static (CompatibilitySeverity Severity, string StatusText, string Details) EvaluateBiosAndOs(string biosType, string osText)
    {
        if (string.IsNullOrWhiteSpace(biosType))
            return (CompatibilitySeverity.Warning, "Не проверено", "Не указан тип BIOS/UEFI материнской платы; CSM/UEFI и Secure Boot требуют ручной проверки.");

        var isUefi = biosType.Contains("UEFI", StringComparison.OrdinalIgnoreCase);
        var osKind = ClassifyWindowsOs(osText);

        if (isUefi)
        {
            if (osKind == WindowsOsKind.Win7OrLower)
                return (CompatibilitySeverity.Error, "Несовместимо", $"При UEFI ({biosType}) ОС «{osText}» (Win 7 и ниже) не запускается.");
            return (CompatibilitySeverity.Ok, "Совместимо", $"UEFI ({biosType}) поддерживает выбранную ОС.");
        }

        if (osKind == WindowsOsKind.Win10OrHigher)
            return (CompatibilitySeverity.Error, "Несовместимо", $"При BIOS ({biosType}, не UEFI) ОС «{osText}» (Win 10 и выше) не устанавливается.");

        return (CompatibilitySeverity.Ok, "Совместимо", $"Классический BIOS ({biosType}) совместим с выбранной ОС.");
    }

    private enum WindowsOsKind { OtherOrUnknown, Win7OrLower, Win8To81, Win10OrHigher }

    private static WindowsOsKind ClassifyWindowsOs(string osText)
    {
        if (string.IsNullOrWhiteSpace(osText)) return WindowsOsKind.OtherOrUnknown;
        var lower = osText.ToLowerInvariant();
        if (lower.Contains("windows 11") || lower.Contains("windows 10") || lower.Contains("server 2016") || lower.Contains("server 2019") || lower.Contains("server 2022") || lower.Contains("server 2025"))
            return WindowsOsKind.Win10OrHigher;
        if (lower.Contains("windows 8.1") || lower.Contains("windows 8") || lower.Contains("server 2012"))
            return WindowsOsKind.Win8To81;
        if (lower.Contains("windows 7") || lower.Contains("vista") || lower.Contains("windows xp") || lower.Contains("windows 2000") || lower.Contains("server 2008") || lower.Contains("server 2003"))
            return WindowsOsKind.Win7OrLower;
        return WindowsOsKind.OtherOrUnknown;
    }

    private static bool TryCheckPciCompatibility(IReadOnlyList<string> boardSlots, string gpuBus, out string reason)
    {
        var gpuNorm = gpuBus.Trim().ToUpperInvariant();
        var gpuIsAgp = gpuNorm.Contains("AGP");
        var gpuIsPcie = gpuNorm.Contains("PCIE");
        var gpuIsLegacyPci = !gpuIsAgp && !gpuIsPcie && Regex.IsMatch(gpuNorm, @"\bPCI\b");

        var boardHasAgp = boardSlots.Any(s => s.Contains("AGP", StringComparison.OrdinalIgnoreCase));
        var boardPcieSlots = boardSlots.Where(s => s.Contains("PCIE", StringComparison.OrdinalIgnoreCase)).ToList();
        var boardHasLegacyPci = boardSlots.Any(s => !s.Contains("PCIE", StringComparison.OrdinalIgnoreCase) && Regex.IsMatch(s, @"\bPCI\b", RegexOptions.IgnoreCase));

        if (gpuIsAgp)
        {
            if (boardHasAgp) { reason = $"Найдены слоты AGP на плате ({string.Join(", ", boardSlots)})."; return true; }
            reason = $"Видеокарте {gpuBus} нужен слот AGP; на плате найдены только: {string.Join(", ", boardSlots)}.";
            return false;
        }

        if (gpuIsLegacyPci)
        {
            if (boardHasLegacyPci) { reason = $"Найдены слоты PCI на плате ({string.Join(", ", boardSlots)})."; return true; }
            reason = $"Видеокарте {gpuBus} нужен слот PCI; на плате найдены только: {string.Join(", ", boardSlots)}.";
            return false;
        }

        if (gpuIsPcie)
        {
            if (boardPcieSlots.Count == 0)
            {
                reason = $"Видеокарте {gpuBus} нужен слот PCIe; на плате нет слотов PCIe ({string.Join(", ", boardSlots)}).";
                return false;
            }

            var gpuGen = ExtractPciGen(gpuNorm);
            var maxBoardGen = boardPcieSlots.Select(ExtractPciGen).DefaultIfEmpty(0).Max();

            if (gpuGen > 0 && maxBoardGen > 0 && gpuGen > maxBoardGen)
            {
                reason = $"Интерфейс GPU {gpuBus} (PCIe {gpuGen}.0) выше максимального слота платы (PCIe {maxBoardGen}.0).";
                return false;
            }

            reason = $"Совместимо по шине ({gpuBus} ↔ {string.Join(", ", boardPcieSlots)}).";
            return true;
        }

        reason = $"Неизвестный интерфейс PCI ({gpuBus}); требуется ручная проверка.";
        return true;
    }

    private static int ExtractPciGen(string spec)
    {
        var m = Regex.Match(spec, @"PCIE\s*(\d+)(?:\.\d+)?", RegexOptions.IgnoreCase);
        return m.Success && int.TryParse(m.Groups[1].Value, out var gen) ? gen : 0;
    }

    private static bool IsSoDimm(string text) => !string.IsNullOrWhiteSpace(text) && Regex.IsMatch(text, @"\bSO-?DIMM\b", RegexOptions.IgnoreCase);
    private static string ExtractMemoryFormFactor(string text) => IsSoDimm(text) ? "SO-DIMM" : Regex.IsMatch(text, @"\bDIMM\b", RegexOptions.IgnoreCase) ? "DIMM" : string.Empty;
    private static string ExtractBiosType(string text) => new[] { "UEFI AMI", "UEFI", "AMI", "Award", "Phoenix" }.FirstOrDefault(b => text.Contains(b, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
    private static string FirstNonEmpty(params string?[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v) && v.Trim() != "—")?.Trim() ?? string.Empty;
    private static string ExtractToken(string text, params string[] tokens) => tokens.FirstOrDefault(t => text.Contains(t, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
    private static string ExtractSocket(string text) => new[] { "LGA1851", "LGA1700", "LGA1200", "LGA1151", "LGA1150", "LGA1155", "LGA1156", "LGA775", "AM5", "AM4", "TR4", "AM3+", "AM3" }.FirstOrDefault(s => text.Contains(s, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
    private static string ExtractChipset(string text) => KnownChipsets.FirstOrDefault(c => text.Contains(c, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
    private static string ExtractDdr(string text) => new[] { "DDR5", "DDR4", "DDR3", "DDR2" }.FirstOrDefault(d => text.Contains(d, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
    private static string ExtractFormFactor(string text) => new[] { "E-ATX", "SSI-EEB", "Mini-ITX", "mATX", "SFX-L", "SFX", "TFX", "ATX" }.FirstOrDefault(ff => text.Contains(ff, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;

    private static int ParseWatts(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;
        var match = Regex.Match(text, @"(\d{2,4})\s*(?:Вт|W)\b", RegexOptions.IgnoreCase);
        if (match.Success && int.TryParse(match.Groups[1].Value, out var w))
            return w;

        var digits = new string(text.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out var fallback) ? fallback : 0;
    }
}

public static class PcCompatibilityValidator
{
    public static bool Validate(MotherboardSpec? board, ProcessorSpec? cpu, MemoryModuleSpec? ram, PowerSupplySpec? psu, out string message)
    {
        if (board is null || cpu is null || ram is null || psu is null)
        {
            message = "Не выбраны все обязательные комплектующие (плата, процессор, ОЗУ, БП).";
            return false;
        }
        if (!string.Equals(board.Platform, cpu.Manufacturer, StringComparison.OrdinalIgnoreCase))
        {
            message = $"Несовместимость: платформа платы {board.Platform} не совпадает с производителем CPU {cpu.Manufacturer}.";
            return false;
        }
        if (!string.Equals(board.Socket, cpu.Socket, StringComparison.OrdinalIgnoreCase))
        {
            message = $"Несовместимость: сокет платы {board.Socket} не подходит для CPU {cpu.Socket}.";
            return false;
        }
        var supportedChipsets = cpu.SupportedChipsets.Split([',', ';', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (supportedChipsets.Length > 0 && !supportedChipsets.Any(c => c.Equals(board.Chipset, StringComparison.OrdinalIgnoreCase)))
        {
            message = $"Несовместимость: чипсет {board.Chipset} не поддерживается CPU ({cpu.SupportedChipsets}).";
            return false;
        }
        if (Regex.IsMatch($"{ram.FormFactor} {ram.ModelName}", @"\bSO-?DIMM\b", RegexOptions.IgnoreCase))
        {
            message = $"Несовместимость: память SO-DIMM ({ram.FormFactor}) не допускается для сборки ПК.";
            return false;
        }
        if (!string.Equals(board.MemoryType, ram.MemoryType, StringComparison.OrdinalIgnoreCase))
        {
            message = $"Несовместимость: плата поддерживает {board.MemoryType}, а выбрана ОЗУ {ram.MemoryType}.";
            return false;
        }
        if (!string.Equals(board.FormFactor, psu.FormFactor, StringComparison.OrdinalIgnoreCase) && !psu.FormFactor.Equals("ATX", StringComparison.OrdinalIgnoreCase))
        {
            message = $"Несовместимость: форм-фактор БП {psu.FormFactor} может не подойти для платы {board.FormFactor}.";
            return false;
        }
        var watts = ParseWatts(psu.Wattage);
        if (watts < 350)
        {
            message = $"Несовместимость: мощность БП {psu.Wattage} недостаточна для сборки АРМ (минимум 350 Вт).";
            return false;
        }
        message = "Комплектующие совместимы.";
        return true;
    }

    public static bool ValidateVideoOutputMatch(GraphicsCardSpec? gpu, MonitorSpecRow? monitor, out string message)
    {
        if (gpu is null || monitor is null)
        {
            message = "Не выбрана видеокарта или монитор для проверки портов.";
            return false;
        }
        var gpuPorts = gpu.ParsedVideoPorts;
        var monPorts = monitor.ParsedVideoPorts;
        var common = gpuPorts.Keys.Where(k => monPorts.Keys.Any(m => SpecQuantityParser.NormalizeKey(m).Equals(SpecQuantityParser.NormalizeKey(k), StringComparison.OrdinalIgnoreCase))).ToList();
        if (common.Count == 0)
        {
            message = $"Нет общих видеоразъёмов между GPU ({gpu.VideoPorts}) и монитором ({monitor.VideoPorts}).";
            return false;
        }
        var details = common.Select(k => $"{k}: GPU ×{gpuPorts.GetCount(k)} / Монитор ×{monPorts.GetCount(k)}");
        message = $"Совместимые порты: {string.Join(", ", details)}.";
        return true;
    }

    private static int ParseWatts(string text)
    {
        var digits = new string(text.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out var w) ? w : 0;
    }
}