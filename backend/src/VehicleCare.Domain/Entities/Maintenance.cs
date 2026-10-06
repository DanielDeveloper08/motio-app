namespace VehicleCare.Domain.Entities;

public enum MaintenanceStatus { UpToDate, DueSoon, Overdue, Unknown }

public sealed class MaintenanceType
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Symbol { get; private set; } = "wrench.and.screwdriver";
    public bool SupportsOilDetails { get; private set; }
    private MaintenanceType() { }
    public MaintenanceType(Guid id, string code, string name, string symbol, bool supportsOilDetails = false)
    { Id = id; Code = code; Name = name; Symbol = symbol; SupportsOilDetails = supportsOilDetails; }
}

public sealed class MaintenanceRecord
{
    public Guid Id { get; private set; }
    public Guid VehicleId { get; private set; }
    public Guid MaintenanceTypeId { get; private set; }
    public DateOnly PerformedOn { get; private set; }
    public int? Mileage { get; private set; }
    public string? Workshop { get; private set; }
    public string? Notes { get; private set; }
    public string? OilType { get; private set; }
    public string? OilBrand { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Expense? Expense { get; private set; }
    public List<Document> Documents { get; private set; } = [];
    private MaintenanceRecord() { }
    public MaintenanceRecord(Guid id, Guid vehicleId, Guid typeId, DateOnly performedOn, int? mileage,
        string? workshop, string? notes, string? oilType, string? oilBrand, DateTimeOffset now)
    {
        if (id == Guid.Empty || vehicleId == Guid.Empty || typeId == Guid.Empty) throw new ArgumentException("Identificador inválido.");
        if (mileage < 0) throw new ArgumentOutOfRangeException(nameof(mileage));
        Id = id; VehicleId = vehicleId; MaintenanceTypeId = typeId; PerformedOn = performedOn; Mileage = mileage;
        Workshop = Clean(workshop); Notes = Clean(notes); OilType = Clean(oilType); OilBrand = Clean(oilBrand); CreatedAt = now;
    }
    public void SetExpense(decimal amount, string currency, DateTimeOffset now) => Expense = new Expense(Id, amount, currency, now);
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class MaintenanceSchedule
{
    public Guid Id { get; private set; }
    public Guid VehicleId { get; private set; }
    public Guid MaintenanceTypeId { get; private set; }
    public Guid? SourceRecordId { get; private set; }
    public int? BaseMileage { get; private set; }
    public DateOnly BaseDate { get; private set; }
    public int? IntervalMileage { get; private set; }
    public int? IntervalMonths { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset UpdatedAt { get; private set; }
    private MaintenanceSchedule() { }
    public MaintenanceSchedule(Guid id, Guid vehicleId, Guid typeId, Guid? sourceRecordId, int? baseMileage,
        DateOnly baseDate, int? intervalMileage, int? intervalMonths, DateTimeOffset now)
    {
        Id = id; VehicleId = vehicleId; MaintenanceTypeId = typeId;
        Configure(sourceRecordId, baseMileage, baseDate, intervalMileage, intervalMonths, now);
    }
    public void Configure(Guid? sourceRecordId, int? baseMileage, DateOnly baseDate,
        int? intervalMileage, int? intervalMonths, DateTimeOffset now)
    {
        if (intervalMileage is null && intervalMonths is null) throw new ArgumentException("Configura al menos un intervalo.");
        if (intervalMileage is <= 0 || intervalMonths is <= 0) throw new ArgumentOutOfRangeException(nameof(intervalMileage));
        if (intervalMileage.HasValue && !baseMileage.HasValue) throw new ArgumentException("El intervalo por kilometraje requiere kilometraje base.");
        SourceRecordId = sourceRecordId; BaseMileage = baseMileage; BaseDate = baseDate;
        IntervalMileage = intervalMileage; IntervalMonths = intervalMonths; UpdatedAt = now; IsActive = true;
    }
}

public sealed class Expense
{
    public Guid Id { get; private set; }
    public Guid MaintenanceRecordId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "USD";
    public DateTimeOffset CreatedAt { get; private set; }
    private Expense() { }
    public Expense(Guid recordId, decimal amount, string currency, DateTimeOffset now)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        Id = Guid.NewGuid(); MaintenanceRecordId = recordId; Amount = amount;
        Currency = currency.Trim().ToUpperInvariant(); CreatedAt = now;
    }
}

public sealed class Document
{
    public Guid Id { get; private set; }
    public Guid VehicleId { get; private set; }
    public Guid? MaintenanceRecordId { get; private set; }
    public string StorageKey { get; private set; } = "";
    public string FileName { get; private set; } = "";
    public string ContentType { get; private set; } = "";
    public long Size { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    private Document() { }
    public Document(Guid vehicleId, Guid? recordId, string storageKey, string fileName, string contentType, long size, DateTimeOffset now)
    { Id = Guid.NewGuid(); VehicleId = vehicleId; MaintenanceRecordId = recordId; StorageKey = storageKey; FileName = fileName; ContentType = contentType; Size = size; CreatedAt = now; }
}

public static class MaintenanceCatalog
{
    public static readonly IReadOnlyList<MaintenanceType> All =
    [
        Item("oil-change", "Cambio de aceite", "oilcan.fill", true),
        Item("oil-filter", "Filtro de aceite", "cylinder.fill"),
        Item("air-filter", "Filtro de aire", "air.purifier.fill"),
        Item("brakes", "Frenos", "brakesignal"),
        Item("battery", "Batería", "minus.plus.batteryblock.fill"),
        Item("tires", "Neumáticos", "tire"),
        Item("coolant", "Refrigerante", "thermometer.medium"),
        Item("spark-plugs", "Bujías", "bolt.fill"),
        Item("transmission", "Transmisión", "gearshape.2.fill"),
        Item("motorcycle-chain", "Cadena para motos", "link"),
        Item("general", "Mantenimiento general", "wrench.and.screwdriver.fill"),
        Item("other", "Otro", "ellipsis.circle.fill")
    ];
    private static MaintenanceType Item(string code, string name, string symbol, bool oil = false) =>
        new(Guid.ParseExact(Convert.ToHexString(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes("motio:" + code))), "N"), code, name, symbol, oil);
}
