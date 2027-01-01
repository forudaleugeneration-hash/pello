using System;
using System.Collections.Generic;
using System.Linq;

namespace AssetInventory.Desktop.ViewModels;

public sealed record DiagnosticCriterion(
    string DeviceType,
    string Symptom,
    string DetailOption,
    string ProbableFault,
    string RecommendedRepairPlace,
    string TargetComponentHint);

public sealed record BiosBeepCodeInfo(
    string BiosVendor,
    string Pattern,
    string Meaning,
    string AffectedComponent,
    string RepairPlace);

public sealed record BsodCodeInfo(
    string StopCode,
    string HexCode,
    string Meaning,
    string AffectedComponent,
    string RepairPlace);

public sealed record WorkstationProfile(
    string AccountLogin,
    string EmployeeName,
    string Department,
    string Building,
    string Room,
    string PcInventoryNumber,
    string MonitorInv,
    string KeyboardInv,
    string MotherboardModel,
    string BiosVendor,
    string CpuModel,
    string RamSpec,
    string GpuSpec,
    string StorageSpec,
    string PsuSpec)
{
    public string DisplayTitle => $"{EmployeeName} ({AccountLogin}) — {Building}, {Room} · ПК {PcInventoryNumber}";
    public string HardwareSummary =>
        $"Приписано к УЗ: ПК [{PcInventoryNumber}], Монитор [{MonitorInv}], Клавиатура [{KeyboardInv}] · " +
        $"МП: {MotherboardModel} [{BiosVendor}] · CPU: {CpuModel} · RAM: {RamSpec} · GPU: {GpuSpec} · SSD: {StorageSpec} · БП: {PsuSpec}";

    public bool OwnsDeviceInventory(string deviceType, string inventoryNumber) =>
        deviceType switch
        {
            "Системный блок" => PcInventoryNumber.Equals(inventoryNumber, StringComparison.OrdinalIgnoreCase),
            "Монитор" => MonitorInv.Equals(inventoryNumber, StringComparison.OrdinalIgnoreCase),
            "Клавиатура" => KeyboardInv.Equals(inventoryNumber, StringComparison.OrdinalIgnoreCase),
            _ => false
        };
}

public sealed record DiagnosticResolution(
    string FaultTitle,
    string RepairPlace,
    string AffectedComponent,
    string TechnicalSummary);

public static class ErrorUn
{
    public static IReadOnlyList<string> SupportedDeviceTypes { get; } =
    [
        "Принтер лазерный",
        "МФУ А3 сетевое",
        "Сканер поточный",
        "Системный блок",
        "Монитор",
        "Клавиатура",
        "ИБП"
    ];

    public static IReadOnlyList<string> ReviewStatuses { get; } =
    [
        "—",
        "В рассмотрении",
        "Рассмотрена мастером",
        "Решена на месте (на заводе)",
        "Ремонтируется на заводе",
        "Отправлено в сервисный центр"
    ];

    public static IReadOnlyList<BiosBeepCodeInfo> BiosBeepCodes { get; } =
    [
        // AMI BIOS
        new("AMI BIOS", "1 короткий", "Нормальное прохождение POST (ошибок нет)", "Материнская плата / POST", "—"),
        new("AMI BIOS", "2 коротких", "Ошибка чётности оперативной памяти (Parity Error)", "Оперативная память (RAM)", "На заводе"),
        new("AMI BIOS", "3 коротких", "Ошибка первых 64 КБ оперативной памяти (Base 64K RAM)", "Оперативная память (RAM)", "На заводе"),
        new("AMI BIOS", "4 коротких", "Неисправность системного таймера на материнской плате", "Материнская плата", "В сервисном центре"),
        new("AMI BIOS", "5 коротких", "Ошибка центрального процессора (CPU)", "Процессор / сокет МП", "В сервисном центре"),
        new("AMI BIOS", "6 коротких", "Ошибка контроллера клавиатуры / Gate A20", "Контроллер ввода-вывода МП / клавиатура", "На заводе"),
        new("AMI BIOS", "7 коротких", "Ошибка виртуального режима / исключение процессора", "Процессор / материнская плата", "В сервисном центре"),
        new("AMI BIOS", "8 коротких", "Ошибка памяти видеоадаптера (Display Memory R/W)", "Видеокарта (GPU)", "На заводе"),
        new("AMI BIOS", "9 коротких", "Ошибка контрольной суммы ПЗУ BIOS", "Микросхема BIOS / материнская плата", "В сервисном центре"),
        new("AMI BIOS", "10 коротких", "Ошибка записи/чтения регистра CMOS", "Батарейка CR2032 / чипсет МП", "На заводе"),
        new("AMI BIOS", "11 коротких", "Ошибка кэш-памяти L2 процессора", "Процессор (CPU)", "В сервисном центре"),
        new("AMI BIOS", "1 длинный, 2 коротких", "Ошибка инициализации видеоподсистемы", "Видеокарта (GPU) / слот PCIe", "На заводе"),
        new("AMI BIOS", "1 длинный, 3 коротких", "Ошибка памяти выше 64 КБ или видеопамяти", "Оперативная память (RAM) / GPU", "На заводе"),
        new("AMI BIOS", "1 длинный, 8 коротких", "Не подключён дисплей или неисправна видеокарта", "Видеокарта / кабель монитора", "На заводе"),
        new("AMI BIOS", "1 длинный, 9 коротких", "Повреждение Flash ROM / прошивки BIOS", "Материнская плата (программатор)", "В сервисном центре"),
        new("AMI BIOS", "Непрерывный сигнал", "Неисправность блока питания или залипание питания", "Блок питания (БП) / МП", "На заводе"),

        // Award / Phoenix BIOS
        new("Award / Phoenix", "1 короткий", "Успешный запуск POST", "Нет неисправности", "—"),
        new("Award / Phoenix", "2 коротких", "Некритическая ошибка настроек CMOS", "Батарейка CMOS / сброс BIOS", "На заводе"),
        new("Award / Phoenix", "1 длинный, 1 короткий", "Ошибка материнской платы или модулей RAM", "Оперативная память / МП", "На заводе"),
        new("Award / Phoenix", "1 длинный, 2 коротких", "Ошибка видеокарты (не инициализируется экран)", "Видеокарта (GPU)", "На заводе"),
        new("Award / Phoenix", "1 длинный, 3 коротких", "Ошибка контроллера клавиатуры или видеопамяти", "Клавиатура / видеоадаптер", "На заводе"),
        new("Award / Phoenix", "1 длинный, 9 коротких", "Ошибка чтения BIOS ROM", "Микросхема BIOS", "В сервисном центре"),
        new("Award / Phoenix", "Повторяющиеся длинные", "Модули оперативной памяти не обнаружены / не вставлены", "Оперативная память (RAM)", "На заводе"),
        new("Award / Phoenix", "Повторяющиеся короткие", "Проблема питания или КЗ на материнской плате", "Блок питания (БП) / МП", "В сервисном центре"),
        new("Award / Phoenix", "Сирена (двухтональный)", "Перегрев процессора или отказ кулера CPU", "Система охлаждения CPU / термопаста", "На заводе"),
        new("Award / Phoenix", "1-3-1-1 (Phoenix)", "Ошибка регенерации DRAM", "Оперативная память (RAM)", "На заводе"),
        new("Award / Phoenix", "1-3-4-1 (Phoenix)", "Ошибка адресации оперативной памяти", "Оперативная память (RAM)", "На заводе"),
        new("Award / Phoenix", "1-4-1-1 (Phoenix)", "Ошибка линий данных RAM", "Оперативная память (RAM)", "На заводе"),

        // Dell
        new("Dell", "1 сигнал (1-1-1)", "Сбой BIOS ROM / повреждение прошивки", "Материнская плата", "В сервисном центре"),
        new("Dell", "2 сигнала (1-2)", "Оперативная память не обнаружена", "Оперативная память (RAM)", "На заводе"),
        new("Dell", "3 сигнала (1-3)", "Сбой чипсета / RTC / Super I/O на плате", "Материнская плата", "В сервисном центре"),
        new("Dell", "4 сигнала (2-2)", "Ошибка чтения/записи оперативной памяти", "Оперативная память (RAM)", "На заводе"),
        new("Dell", "5 сигналов (2-3)", "Разряжена батарейка CMOS / сбой часов RTC", "Батарейка CR2032", "На заводе"),
        new("Dell", "6 сигналов (3-1)", "Сбой видеокарты или видеочипа", "Видеокарта (GPU)", "На заводе"),
        new("Dell", "7 сигналов (3-2)", "Критическая ошибка процессора (CPU)", "Процессор (CPU)", "В сервисном центре"),

        // HP
        new("HP", "1 короткий, 1 длинный", "Проблема с модулем оперативной памяти", "Оперативная память (RAM)", "На заводе"),
        new("HP", "2 коротких, 1 длинный", "Видеоадаптер не обнаружен или не инициализирован", "Видеокарта (GPU)", "На заводе"),
        new("HP", "3 коротких, 1 длинный", "Ошибка инициализации процессора", "Процессор / МП", "В сервисном центре"),
        new("HP", "4 коротких, 1 длинный", "Ошибка питания / сбой VRM или БП", "Блок питания (БП) / МП", "В сервисном центре"),
        new("HP", "5 коротких", "Общая неисправность системной платы", "Материнская плата", "В сервисном центре"),

        // Lenovo / IBM
        new("Lenovo / IBM", "1 длинный, 2 коротких", "Ошибка системной платы или видеоадаптера", "Видеокарта / МП", "В сервисном центре"),
        new("Lenovo / IBM", "1 длинный, 3 коротких", "Ошибка оперативной памяти", "Оперативная память (RAM)", "На заводе"),
        new("Lenovo / IBM", "3 коротких, 1 длинный", "Неисправность модулей DIMM / контроллера памяти", "Оперативная память (RAM)", "На заводе"),
        new("Lenovo / IBM", "4 цикла по 4 коротких", "Ошибка чипа безопасности TPM / платы", "Материнская плата", "В сервисном центре")
    ];

    public static IReadOnlyList<BsodCodeInfo> BsodCodes { get; } =
    [
        new("MEMORY_MANAGEMENT", "0x0000001A", "Критическая ошибка управления памятью (битые сектора RAM)", "Оперативная память (RAM)", "На заводе"),
        new("IRQL_NOT_LESS_OR_EQUAL", "0x0000000A", "Обращение драйвера к неверному адресу памяти / сбой RAM", "Оперативная память (RAM) / драйвер", "На заводе"),
        new("PAGE_FAULT_IN_NONPAGED_AREA", "0x00000050", "Повреждённые данные в невыгружаемой памяти (RAM / диск)", "Оперативная память / SSD", "На заводе"),
        new("WHEA_UNCORRECTABLE_ERROR", "0x00000124", "Аппаратная ошибка процессора, шины PCIe или перегрев VRM", "Процессор (CPU) / материнская плата", "В сервисном центре"),
        new("VIDEO_TDR_FAILURE", "0x00000116", "Видеодрайвер перестал отвечать / отвал видеочипа", "Видеокарта (GPU)", "В сервисном центре"),
        new("INACCESSIBLE_BOOT_DEVICE", "0x0000007B", "Потерян загрузочный накопитель SSD/HDD или слетел режим AHCI/RAID", "Накопитель SSD/HDD / шлейф SATA", "На заводе"),
        new("UNMOUNTABLE_BOOT_VOLUME", "0x000000ED", "Повреждение файловой системы или деградация ячеек SSD", "Накопитель SSD/HDD", "На заводе"),
        new("CRITICAL_PROCESS_DIED", "0x000000EF", "Аварийное завершение системного процесса ОС / сбой SSD", "Накопитель SSD / ОС", "На заводе"),
        new("DPC_WATCHDOG_VIOLATION", "0x00000133", "Зависание контроллера накопителя или драйвера ввода-вывода", "Накопитель SSD / материнская плата", "На заводе"),
        new("MACHINE_CHECK_EXCEPTION", "0x0000009C", "Аппаратный сбой ядра CPU или нестабильное питание БП", "Процессор / блок питания (БП)", "В сервисном центре")
    ];

    public static IReadOnlyList<DiagnosticCriterion> Criteria { get; } =
    [
        new("Принтер лазерный", "Полосит при печати", "Чёрные вертикальные полосы по краям", "Износ фотобарабана (OPC-Drum) / ракеля", "На заводе", "Картридж / фотобарабан"),
        new("Принтер лазерный", "Полосит при печати", "Белые непропечатанные полосы вдоль листа", "Загрязнение оптики лазера или магнитного вала", "На заводе", "Блок лазера / картридж"),
        new("Принтер лазерный", "Полосит при печати", "Серый фон и поперечные полосы по всему листу", "Износ коротрона / ролика первичного заряда (PCR)", "На заводе", "Картридж / коротрон"),
        new("Принтер лазерный", "Полосит при печати", "Повторяющиеся пятна каждые 75 мм", "Повреждение термоплёнки / узел закрепления (фьюзер)", "В сервисном центре", "Узел термозакрепления"),
        new("Принтер лазерный", "Тонер осыпается / размазывается", "Не запекается изображение на бумаге", "Неисправность нагревательного элемента / термоплёнки", "В сервисном центре", "Печка (фьюзер)"),
        new("Принтер лазерный", "Не берёт или заминает бумагу", "Захватывает сразу по несколько листов или буксует", "Износ ролика захвата и тормозной площадки", "На заводе", "Тракт подачи бумаги"),
        new("Принтер лазерный", "Не включается", "Не горит индикация питания после скачка сети", "Сгоревший предохранитель / плата питания принтера", "В сервисном центре", "Блок питания принтера"),
        new("Принтер лазерный", "Теряет связь с ПК / код ошибки", "Печать обрывается, мигают все индикаторы", "Неисправность платы форматера", "В сервисном центре", "Плата форматера"),

        new("МФУ А3 сетевое", "Полосит при печати", "Дефекты только при печати с ПК (копия чистая)", "Износ блока фотобарабана или блока проявки", "В сервисном центре", "Драм-юнит / блок проявки"),
        new("МФУ А3 сетевое", "Полосит при копировании/сканировании", "Чёрная линия строго в одном месте при протяжке АПД", "Загрязнение узкого стекла экспонирования АПД", "На заводе", "Узел автоподатчика (АПД)"),
        new("МФУ А3 сетевое", "Ошибка «Узел проявки не установлен»", "Не определяет девелопер-юнит", "Обрыв датчика / износ блока проявки", "В сервисном центре", "Блок проявки"),
        new("МФУ А3 сетевое", "Замятие в дуплексе / печке", "Бумага застревает при двусторонней печати", "Износ шестерён привода и датчиков регистрации", "В сервисном центре", "Узел дуплекса"),

        new("Сканер поточный", "Цветные/чёрные полосы на скане", "Полоса идёт через весь скан документа", "Загрязнение или царапина линейки CIS-сенсора", "На заводе", "Оптический сенсор CIS"),
        new("Сканер поточный", "Захватывает пачку листов сразу", "Не разделяет листы при поточной подаче", "Износ реверсивного (тормозного) ролика", "На заводе", "Ролик отделения"),
        new("Сканер поточный", "Не определяется по USB", "Неизвестное USB-устройство / обрыв связи", "Повреждение USB-кабеля или контроллера интерфейса", "На заводе", "Интерфейсная плата"),

        new("Системный блок", "Не включается полностью", "Слышен писк спикера при запуске (POST)", "Аппаратная ошибка по сигналу BIOS (см. код сигнала)", "На заводе", "Компонент по коду BIOS"),
        new("Системный блок", "Не включается полностью", "Кулеры крутятся, чёрный экран, писка нет", "Сбой питания +12В БП / отвал ОЗУ или видеокарты", "На заводе", "Блок питания / RAM / GPU"),
        new("Системный блок", "Не включается полностью", "Вообще не реагирует на кнопку питания", "Сгоревший блок питания (БП) или кнопка/дежурка МП", "На заводе", "Блок питания (БП)"),
        new("Системный блок", "Самопроизвольно отключается", "Выключается под нагрузкой в цехе / через 5-10 мин", "Перегрев CPU (высохла термопаста) или просадка БП", "На заводе", "Охлаждение CPU / БП"),
        new("Системный блок", "Циклическая загрузка (Boot Loop)", "Перезагружается до или во время логотипа Windows", "Сбой модулей ОЗУ, повреждение загрузочного SSD или БП", "На заводе", "Оперативная память / SSD"),
        new("Системный блок", "Синий экран смерти (BSOD)", "Появляется STOP-код Windows", "Критический сбой оборудования или драйвера (см. код BSOD)", "На заводе", "RAM / SSD / GPU / CPU"),

        new("Монитор", "Не включается / мигает индикатор", "Подсветка загорается на 1 секунду и гаснет", "Вздутие конденсаторов БП или деградация LED-подсветки", "В сервисном центре", "Плата питания / подсветка"),
        new("Монитор", "Нет сигнала / артефакты", "Полосы, мерцание или пропадает изображение", "Повреждён кабель DP/HDMI/VGA или контроллер матрицы", "На заводе", "Видеокабель / скалер"),

        new("Клавиатура", "Не печатают отдельные клавиши / залипание", "Попадание СОЖ, пыли или износ мембраны", "Замена промышленной/офисной клавиатуры", "На заводе", "Клавиатура в сборе"),
        new("Клавиатура", "Не определяется ПК", "Перебит кабель или неисправен USB-контроллер", "Замена клавиатуры", "На заводе", "Кабель / контроллер USB"),

        new("ИБП", "Не держит нагрузку при отключении сети", "Мгновенно выключается и пищит", "Деградация аккумуляторной батареи (АКБ 12V 7/9Ah)", "На заводе", "АКБ ИБП"),
        new("ИБП", "Не включается / запах гари", "Сработал автомат или сгорел инвертор", "Пробой силовых ключей инвертора / предохранителя", "В сервисном центре", "Плата инвертора ИБП")
    ];

    public static IReadOnlyList<string> GetSymptomsForDevice(string? deviceType)
    {
        var safeType = deviceType ?? string.Empty;
        var list = Criteria
            .Where(c => c.DeviceType.Equals(safeType, StringComparison.OrdinalIgnoreCase))
            .Select(c => c.Symptom)
            .Distinct()
            .ToList();

        return list.Count > 0 ? list : ["Общая неисправность"];
    }

    public static IReadOnlyList<string> GetDetailsForSymptom(string? deviceType, string? symptom)
    {
        var safeType = deviceType ?? string.Empty;
        var safeSymptom = symptom ?? string.Empty;
        var list = Criteria
            .Where(c => c.DeviceType.Equals(safeType, StringComparison.OrdinalIgnoreCase)
                     && c.Symptom.Equals(safeSymptom, StringComparison.OrdinalIgnoreCase))
            .Select(c => c.DetailOption)
            .Distinct()
            .ToList();

        return list.Count > 0 ? list : ["Требуется диагностика инженера"];
    }

    public static IReadOnlyList<BiosBeepCodeInfo> GetBeepCodesForBios(string? biosVendor)
    {
        if (string.IsNullOrWhiteSpace(biosVendor))
            return BiosBeepCodes;

        var filtered = BiosBeepCodes
            .Where(b => b.BiosVendor.Contains(biosVendor, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return filtered.Count > 0 ? filtered : BiosBeepCodes;
    }

    public static DiagnosticResolution Diagnose(
        string? deviceType,
        string? symptom,
        string? detailOption,
        BiosBeepCodeInfo? selectedBeep,
        BsodCodeInfo? selectedBsod,
        WorkstationProfile? workstation)
    {
        var safeType = deviceType ?? "Оргтехника";
        var safeSymptom = symptom ?? "Общая неисправность";
        var safeDetail = detailOption ?? "Требуется диагностика инженера";

        var pcHardware = workstation is null
            ? string.Empty
            : $" | УЗ: {workstation.AccountLogin}, ПК: {workstation.PcInventoryNumber} ({workstation.MotherboardModel})";

        if (safeType.Equals("Системный блок", StringComparison.OrdinalIgnoreCase)
            && safeDetail.Contains("писк", StringComparison.OrdinalIgnoreCase)
            && selectedBeep is not null)
        {
            var fault = $"[{selectedBeep.BiosVendor}: {selectedBeep.Pattern}] {selectedBeep.Meaning}";
            var summary = $"{fault} -> Узел: {selectedBeep.AffectedComponent}{pcHardware}";
            return new DiagnosticResolution(fault, selectedBeep.RepairPlace, selectedBeep.AffectedComponent, summary);
        }

        if (safeType.Equals("Системный блок", StringComparison.OrdinalIgnoreCase)
            && safeSymptom.Contains("BSOD", StringComparison.OrdinalIgnoreCase)
            && selectedBsod is not null)
        {
            var fault = $"[BSOD {selectedBsod.StopCode} ({selectedBsod.HexCode})] {selectedBsod.Meaning}";
            var summary = $"{fault} -> Узел: {selectedBsod.AffectedComponent}{pcHardware}";
            return new DiagnosticResolution(fault, selectedBsod.RepairPlace, selectedBsod.AffectedComponent, summary);
        }

        var match = Criteria.FirstOrDefault(c =>
            c.DeviceType.Equals(safeType, StringComparison.OrdinalIgnoreCase) &&
            c.Symptom.Equals(safeSymptom, StringComparison.OrdinalIgnoreCase) &&
            c.DetailOption.Equals(safeDetail, StringComparison.OrdinalIgnoreCase));

        if (match is not null)
        {
            var summary = $"{match.ProbableFault} (критерий: {match.Symptom} — {match.DetailOption}){pcHardware}";
            return new DiagnosticResolution(match.ProbableFault, match.RecommendedRepairPlace, match.TargetComponentHint, summary);
        }

        var fallbackFault = $"{safeSymptom}: {safeDetail}";
        return new DiagnosticResolution(fallbackFault, "На заводе", safeType, fallbackFault + pcHardware);
    }
}