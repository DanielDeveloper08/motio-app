namespace VehicleCare.Domain.Entities;

public enum VehicleType { Car, Motorcycle, Other }
public enum FuelType { Unknown, Gasoline, Diesel, Hybrid, Electric, Other }

public sealed class Vehicle
{
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public VehicleType Type { get; private set; }
    public string? Brand { get; private set; }
    public string? Model { get; private set; }
    public int? Year { get; private set; }
    public string? Engine { get; private set; }
    public string? Plate { get; private set; }
    public string? Nickname { get; private set; }
    public FuelType FuelType { get; private set; }
    public DateOnly? AcquiredOn { get; private set; }
    public string? PhotoKey { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public List<VehicleMileage> MileageReadings { get; private set; } = [];
    public List<MaintenanceRecord> MaintenanceRecords { get; private set; } = [];
    public List<MaintenanceSchedule> MaintenanceSchedules { get; private set; } = [];

    private Vehicle() { }

    public Vehicle(Guid id, Guid ownerId, VehicleType type, string? brand, string? model,
        int? year, string? engine, string? plate, string? nickname, FuelType fuelType,
        DateOnly? acquiredOn, int? initialMileage, DateTimeOffset now)
    {
        if (id == Guid.Empty || ownerId == Guid.Empty) throw new ArgumentException("Identificador inválido.");
        if (!Enum.IsDefined(type) || !Enum.IsDefined(fuelType)) throw new ArgumentException("Tipo inválido.");
        if (year is < 1886 || year > now.Year + 1) throw new ArgumentException("Año inválido.");
        Id = id;
        OwnerId = ownerId;
        Type = type;
        Brand = Clean(brand);
        Model = Clean(model);
        Year = year;
        Engine = Clean(engine);
        Plate = Clean(plate);
        Nickname = Clean(nickname);
        FuelType = fuelType;
        AcquiredOn = acquiredOn;
        CreatedAt = UpdatedAt = now;
        if (initialMileage.HasValue) MileageReadings.Add(new VehicleMileage(id, initialMileage.Value, now));
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public void Update(VehicleType type, string? brand, string? model, int? year, string? engine,
        string? plate, string? nickname, FuelType fuelType, DateOnly? acquiredOn, DateTimeOffset now)
    {
        if (year is < 1886 || year > now.Year + 1) throw new ArgumentException("Año inválido.");
        Type = type; Brand = Clean(brand); Model = Clean(model); Year = year; Engine = Clean(engine);
        Plate = Clean(plate); Nickname = Clean(nickname); FuelType = fuelType; AcquiredOn = acquiredOn; UpdatedAt = now;
    }

    public void SetPhoto(string key, DateTimeOffset now) { PhotoKey = key; UpdatedAt = now; }
    public void ClearPhoto(DateTimeOffset now) { PhotoKey = null; UpdatedAt = now; }
}
