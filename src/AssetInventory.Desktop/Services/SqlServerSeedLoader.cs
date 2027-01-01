using System;
using System.Collections.Generic;
using AssetInventory.Desktop.Models;
using Microsoft.Data.SqlClient;

namespace AssetInventory.Desktop.Services;

public sealed class SqlServerSeedLoader
{
    private readonly string _connectionString;

    public SqlServerSeedLoader(string connectionString) => _connectionString = connectionString;

    public DbCatalogSnapshot Load()
    {
        var snapshot = new DbCatalogSnapshot();
        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        LoadLocations(conn, snapshot);
        LoadEmployees(conn, snapshot);
        LoadMotherboards(conn, snapshot);
        LoadProcessors(conn, snapshot);
        LoadGraphicsCards(conn, snapshot);
        LoadMemoryModules(conn, snapshot);
        LoadStorageDrives(conn, snapshot);
        LoadPowerSupplies(conn, snapshot);
        LoadMonitors(conn, snapshot);
        LoadMice(conn, snapshot);
        LoadKeyboards(conn, snapshot);
        LoadTemplateModels(conn, snapshot);

        return snapshot;
    }

    private static string SafeGetString(SqlDataReader r, string columnName, string fallback = "")
    {
        try
        {
            var idx = r.GetOrdinal(columnName);
            return r.IsDBNull(idx) ? fallback : r.GetString(idx);
        }
        catch (IndexOutOfRangeException)
        {
            return fallback;
        }
    }

    private static int SafeGetInt(SqlDataReader r, string columnName, int fallback = 0)
    {
        try
        {
            var idx = r.GetOrdinal(columnName);
            return r.IsDBNull(idx) ? fallback : r.GetInt32(idx);
        }
        catch (IndexOutOfRangeException)
        {
            return fallback;
        }
    }

    private static string NormalizeQuantifiedColumn(string raw, string fallback)
    {
        var map = SpecQuantityParser.ParseMap(raw);
        return map.Count > 0 ? SpecQuantityParser.FormatMap(map) : fallback;
    }

    private static void LoadLocations(SqlConnection conn, DbCatalogSnapshot s)
    {
        using var cmd = new SqlCommand("SELECT Id, Department, Building, Room FROM dbo.Locations ORDER BY Building, Room", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            s.Locations.Add(new LocationRecord(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3)));
    }

    private static void LoadEmployees(SqlConnection conn, DbCatalogSnapshot s)
    {
        const string sql = """
            SELECT Id, AccountLogin, FullName, Department, Building, Room,
                   PcInventoryNumber, MonitorInv, KeyboardInv, MouseInv
            FROM dbo.Employees ORDER BY FullName
            """;
        using var cmd = new SqlCommand(sql, conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            s.Employees.Add(new EmployeeRecord(
                r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3),
                r.GetString(4), r.GetString(5), r.GetString(6), r.GetString(7),
                r.GetString(8), r.GetString(9)));
        }
    }

    private static void LoadMotherboards(SqlConnection conn, DbCatalogSnapshot s)
    {
        using var cmd = new SqlCommand("SELECT * FROM dbo.Motherboards", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var rawStorage = SafeGetString(r, "StorageInterfaces", "M.2 ×1, SATA III ×2");
            var rawPci = SafeGetString(r, "PciSlots", "PCIe 4.0 x16 ×1, PCIe 3.0 x1 ×1");
            s.Motherboards.Add(new MotherboardSpec(
                r.GetInt32(0),
                r.GetString(1),
                r.GetString(2),
                r.GetString(3),
                r.GetString(4),
                r.GetString(5),
                r.GetString(6),
                SafeGetString(r, "FormFactor", "mATX"),
                SafeGetInt(r, "MemorySlots", 4),
                NormalizeQuantifiedColumn(rawStorage, "M.2 ×1, SATA III ×2"),
                SafeGetString(r, "NetworkSpec", "1GbE"),
                NormalizeQuantifiedColumn(rawPci, "PCIe 4.0 x16 ×1, PCIe 3.0 x1 ×1")));
        }
    }

    private static void LoadProcessors(SqlConnection conn, DbCatalogSnapshot s)
    {
        using var cmd = new SqlCommand("SELECT * FROM dbo.Processors", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            s.Processors.Add(new ProcessorSpec(
                r.GetInt32(0),
                r.GetString(1),
                r.GetString(2),
                r.GetString(3),
                r.GetString(4),
                r.GetString(5),
                r.GetString(6),
                SafeGetInt(r, "TdpWatts", 65),
                SafeGetString(r, "IntegratedGraphics", "Есть"),
                SafeGetString(r, "Architecture", string.Empty)));
        }
    }

    private static void LoadGraphicsCards(SqlConnection conn, DbCatalogSnapshot s)
    {
        using var cmd = new SqlCommand("SELECT * FROM dbo.GraphicsCards", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var rawPorts = SafeGetString(r, "VideoPorts", "HDMI ×2, DP ×1");
            s.GraphicsCards.Add(new GraphicsCardSpec(
                r.GetInt32(0),
                r.GetString(1),
                r.GetString(2),
                r.GetString(3),
                r.GetInt32(4),
                r.GetString(5),
                SafeGetString(r, "MemoryType", "GDDR6"),
                SafeGetString(r, "BusWidth", "128-bit"),
                SafeGetString(r, "PciInterface", "PCIe 4.0 x16"),
                NormalizeQuantifiedColumn(rawPorts, "HDMI ×2, DP ×1"),
                SafeGetInt(r, "RecommendedPsuWatts", 550)));
        }
    }

    private static void LoadMemoryModules(SqlConnection conn, DbCatalogSnapshot s)
    {
        using var cmd = new SqlCommand("SELECT * FROM dbo.MemoryModules", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            s.MemoryModules.Add(new MemoryModuleSpec(
                r.GetInt32(0),
                r.GetString(1),
                r.GetString(2),
                r.GetString(3),
                r.GetString(4),
                SafeGetString(r, "FormFactor", "DIMM"),
                SafeGetString(r, "EccSupport", "Non-ECC")));
        }
    }

    private static void LoadStorageDrives(SqlConnection conn, DbCatalogSnapshot s)
    {
        using var cmd = new SqlCommand("SELECT * FROM dbo.StorageDrives", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            s.StorageDrives.Add(new StorageDriveSpec(
                r.GetInt32(0),
                r.GetString(1),
                r.GetString(2),
                r.GetInt32(3),
                r.GetString(4),
                r.GetString(5),
                r.GetString(6),
                SafeGetInt(r, "EnduranceTbw", 300)));
        }
    }

    private static void LoadPowerSupplies(SqlConnection conn, DbCatalogSnapshot s)
    {
        using var cmd = new SqlCommand("SELECT * FROM dbo.PowerSupplies", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            s.PowerSupplies.Add(new PowerSupplySpec(
                r.GetInt32(0),
                r.GetString(1),
                r.GetString(2),
                r.GetString(3),
                SafeGetString(r, "FormFactor", "ATX"),
                SafeGetString(r, "AtxStandard", "ATX 3.0"),
                SafeGetString(r, "Modularity", "Полумодульный")));
        }
    }

    private static void LoadMonitors(SqlConnection conn, DbCatalogSnapshot s)
    {
        using var cmd = new SqlCommand("SELECT * FROM dbo.MonitorSpecs", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var rawPorts = r.GetString(7);
            s.Monitors.Add(new MonitorSpecRow(
                r.GetInt32(0),
                r.GetString(1),
                r.GetInt32(2),
                r.GetString(3),
                r.GetString(4),
                r.GetString(5),
                r.GetString(6),
                NormalizeQuantifiedColumn(rawPorts, rawPorts),
                SafeGetString(r, "AspectRatio", "16:9"),
                SafeGetString(r, "Ergonomics", "Наклон")));
        }
    }

    private static void LoadMice(SqlConnection conn, DbCatalogSnapshot s)
    {
        using var cmd = new SqlCommand("SELECT * FROM dbo.MouseSpecs", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            s.Mice.Add(new MouseSpecRow(
                r.GetInt32(0),
                r.GetString(1),
                r.GetInt32(2),
                r.GetString(3),
                r.GetString(4),
                r.GetString(5),
                SafeGetInt(r, "WeightGrams", 85)));
        }
    }

    private static void LoadKeyboards(SqlConnection conn, DbCatalogSnapshot s)
    {
        using var cmd = new SqlCommand("SELECT * FROM dbo.KeyboardSpecs", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            s.Keyboards.Add(new KeyboardSpecRow(
                r.GetInt32(0),
                r.GetString(1),
                r.GetInt32(2),
                r.GetString(3),
                r.GetString(4),
                r.GetString(5),
                SafeGetString(r, "Protection", "Базовая")));
        }
    }

    private static void LoadTemplateModels(SqlConnection conn, DbCatalogSnapshot s)
    {
        using var cmd = new SqlCommand("SELECT Id, TemplateCode, ModelName, ReleaseYear, CriteriaSummary, Notes FROM dbo.TemplateModels", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var row = new ModelCriteriaRow(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetString(4), r.GetString(5));
            s.TemplateModels.Add(row);
            if (!s.ModelsByTemplateCode.TryGetValue(row.TemplateCode, out var list))
            {
                list = [];
                s.ModelsByTemplateCode[row.TemplateCode] = list;
            }
            list.Add(row.ModelName);
        }
    }
}