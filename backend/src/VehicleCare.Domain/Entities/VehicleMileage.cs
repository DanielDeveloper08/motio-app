namespace VehicleCare.Domain.Entities;

public sealed class VehicleMileage
{
    public Guid Id { get; private set; }
    public Guid VehicleId { get; private set; }
    public int Mileage { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private VehicleMileage() { }
    public VehicleMileage(Guid vehicleId, int mileage, DateTimeOffset now)
    {
        if (mileage < 0) throw new ArgumentOutOfRangeException(nameof(mileage));
        Id = Guid.NewGuid();
        VehicleId = vehicleId;
        Mileage = mileage;
        RecordedAt = CreatedAt = now;
    }
}
