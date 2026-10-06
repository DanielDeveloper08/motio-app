using VehicleCare.Domain.Entities;

namespace VehicleCare.Application.Vehicles;

// A stable client-generated ID makes retrying creation safe after a lost response.
public sealed record CreateVehicleRequest(Guid Id, VehicleType Type, string? Brand, string? Model,
    int? Year, string? Engine, string? Plate, string? Nickname, FuelType FuelType,
    DateOnly? AcquiredOn, int? InitialMileage);
public sealed record MileageDto(int Mileage, DateTimeOffset RecordedAt);
public sealed record VehicleDto(Guid Id, VehicleType Type, string? Brand, string? Model,
    int? Year, string? Engine, string? Plate, string? Nickname, FuelType FuelType,
    DateOnly? AcquiredOn, MileageDto? CurrentMileage, string OverallStatus, bool HasPhoto, DateTimeOffset CreatedAt);

public interface IVehicleRepository
{
    Task<IReadOnlyList<VehicleDto>> ListAsync(Guid ownerId, CancellationToken ct);
    Task<VehicleDto?> FindAsync(Guid ownerId, Guid id, CancellationToken ct);
    Task<VehicleDto> AddAsync(Vehicle vehicle, CancellationToken ct);
}
