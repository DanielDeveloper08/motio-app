using Microsoft.EntityFrameworkCore;
using Npgsql;
using VehicleCare.Application.Common;
using VehicleCare.Application.Vehicles;
using VehicleCare.Domain.Entities;
using VehicleCare.Domain.Services;

namespace VehicleCare.Infrastructure.Persistence;

public sealed class VehicleRepository(AppDbContext db) : IVehicleRepository
{
    public async Task<IReadOnlyList<VehicleDto>> ListAsync(Guid ownerId, CancellationToken ct)
    {
        var values = await db.Vehicles.AsNoTracking().Include(x => x.MileageReadings).Include(x => x.MaintenanceSchedules)
            .Where(v => v.OwnerId == ownerId).OrderByDescending(v => v.CreatedAt).ThenBy(v => v.Id).ToListAsync(ct);
        return values.Select(Map).ToList();
    }

    public async Task<VehicleDto?> FindAsync(Guid ownerId, Guid id, CancellationToken ct)
    {
        var value = await db.Vehicles.AsNoTracking().Include(x => x.MileageReadings).Include(x => x.MaintenanceSchedules)
            .SingleOrDefaultAsync(v => v.OwnerId == ownerId && v.Id == id, ct);
        return value is null ? null : Map(value);
    }

    public async Task<VehicleDto> AddAsync(Vehicle vehicle, CancellationToken ct)
    {
        var existing = await FindAsync(vehicle.OwnerId, vehicle.Id, ct);
        if (existing is not null) return MatchRetry(existing, vehicle);
        db.Vehicles.Add(vehicle);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            existing = await FindAsync(vehicle.OwnerId, vehicle.Id, ct);
            if (existing is null) throw new AppException(409, "vehicle_conflict", "No se pudo guardar el vehículo con este identificador.");
            return MatchRetry(existing, vehicle);
        }
        return (await FindAsync(vehicle.OwnerId, vehicle.Id, ct))!;
    }

    private static VehicleDto MatchRetry(VehicleDto existing, Vehicle v)
    {
        if (existing.Type != v.Type || existing.Brand != v.Brand || existing.Model != v.Model || existing.Year != v.Year
            || existing.Engine != v.Engine || existing.Plate != v.Plate || existing.Nickname != v.Nickname
            || existing.FuelType != v.FuelType || existing.AcquiredOn != v.AcquiredOn
            || existing.CurrentMileage?.Mileage != v.MileageReadings.FirstOrDefault()?.Mileage)
            throw new AppException(409, "vehicle_conflict", "El vehículo ya se guardó con otros datos. Actualiza el garage.");
        return existing;
    }

    private static VehicleDto Map(Vehicle v)
    {
        var mileage = v.MileageReadings.OrderByDescending(m => m.RecordedAt).ThenByDescending(m => m.Id).FirstOrDefault();
        var evaluations = v.MaintenanceSchedules.Where(x => x.IsActive)
            .Select(x => MaintenanceCalculator.Evaluate(x, mileage?.Mileage, DateOnly.FromDateTime(DateTime.UtcNow))).ToList();
        var status = evaluations.Any(x => x.Status == MaintenanceStatus.Overdue) ? "overdue"
            : evaluations.Any(x => x.Status == MaintenanceStatus.DueSoon) ? "dueSoon"
            : evaluations.Count > 0 && evaluations.All(x => x.Status == MaintenanceStatus.UpToDate) ? "upToDate" : "unconfigured";
        return new(v.Id, v.Type, v.Brand, v.Model, v.Year, v.Engine, v.Plate, v.Nickname, v.FuelType, v.AcquiredOn,
            mileage is null ? null : new MileageDto(mileage.Mileage, mileage.RecordedAt), status, v.PhotoKey is not null, v.CreatedAt);
    }
}
