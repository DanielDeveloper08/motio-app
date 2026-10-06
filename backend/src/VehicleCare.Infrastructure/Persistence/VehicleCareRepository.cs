using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VehicleCare.Application.Common;
using VehicleCare.Application.VehicleCare;
using VehicleCare.Domain.Entities;

namespace VehicleCare.Infrastructure.Persistence;

public sealed class VehicleCareRepository(AppDbContext db, TimeProvider clock) : IVehicleCareRepository
{
    public Task<Vehicle?> GetVehicleAsync(Guid ownerId, Guid vehicleId, bool tracking, CancellationToken ct)
    {
        var query = db.Vehicles.Include(x => x.MileageReadings).Where(x => x.OwnerId == ownerId && x.Id == vehicleId);
        return (tracking ? query : query.AsNoTracking()).SingleOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<VehicleMileage>> ListMileageAsync(Guid ownerId, Guid vehicleId, CancellationToken ct) =>
        await db.Mileages.AsNoTracking().Where(x => x.VehicleId == vehicleId && db.Vehicles.Any(v => v.Id == vehicleId && v.OwnerId == ownerId))
            .OrderByDescending(x => x.RecordedAt).ThenByDescending(x => x.Id).ToListAsync(ct);

    public async Task<VehicleMileage> AddMileageAsync(Guid ownerId, Guid vehicleId, int mileage, DateTimeOffset recordedAt, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var vehicle = await db.Vehicles.FromSqlInterpolated($"SELECT * FROM \"Vehicles\" WHERE \"Id\" = {vehicleId} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        if (vehicle is null || vehicle.OwnerId != ownerId) throw new AppException(404, "vehicle_not_found", "No encontramos el vehículo.");
        var latest = await db.Mileages.Where(x => x.VehicleId == vehicleId).OrderByDescending(x => x.RecordedAt).ThenByDescending(x => x.Id).FirstOrDefaultAsync(ct);
        if (latest is not null && mileage < latest.Mileage)
            throw new AppException(409, "mileage_cannot_decrease", $"El kilometraje no puede ser menor a {latest.Mileage:N0} km.");
        if (latest is not null && recordedAt < latest.RecordedAt)
            throw new AppException(409, "mileage_date_out_of_order", "La fecha no puede ser anterior a la última lectura.");
        var reading = new VehicleMileage(vehicleId, mileage, recordedAt);
        db.Mileages.Add(reading); await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return reading;
    }

    public async Task<IReadOnlyList<MaintenanceType>> ListMaintenanceTypesAsync(CancellationToken ct) =>
        await db.MaintenanceTypes.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<MaintenanceRecord>> ListMaintenanceAsync(Guid ownerId, Guid vehicleId, CancellationToken ct) =>
        await db.MaintenanceRecords.AsNoTracking().Include(x => x.Expense).Include(x => x.Documents)
            .Where(x => x.VehicleId == vehicleId && db.Vehicles.Any(v => v.Id == vehicleId && v.OwnerId == ownerId))
            .OrderByDescending(x => x.PerformedOn).ThenByDescending(x => x.CreatedAt).ToListAsync(ct);

    public Task<MaintenanceRecord?> GetMaintenanceAsync(Guid ownerId, Guid vehicleId, Guid maintenanceId, CancellationToken ct) =>
        db.MaintenanceRecords.AsNoTracking().Include(x => x.Expense).Include(x => x.Documents)
            .Where(x => x.Id == maintenanceId && x.VehicleId == vehicleId && db.Vehicles.Any(v => v.Id == vehicleId && v.OwnerId == ownerId)).SingleOrDefaultAsync(ct);

    public async Task<MaintenanceRecord> AddMaintenanceAsync(Guid ownerId, Guid vehicleId, MaintenanceRecord record,
        string currency, decimal? cost, int? intervalMileage, int? intervalMonths, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var vehicle = await db.Vehicles.FromSqlInterpolated($"SELECT * FROM \"Vehicles\" WHERE \"Id\" = {vehicleId} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        if (vehicle is null || vehicle.OwnerId != ownerId) throw new AppException(404, "vehicle_not_found", "No encontramos el vehículo.");
        var existing = await db.MaintenanceRecords.Include(x => x.Expense).Include(x => x.Documents).SingleOrDefaultAsync(x => x.Id == record.Id, ct);
        if (existing is not null)
        {
            if (existing.VehicleId != vehicleId || existing.MaintenanceTypeId != record.MaintenanceTypeId || existing.PerformedOn != record.PerformedOn || existing.Mileage != record.Mileage)
                throw new AppException(409, "maintenance_conflict", "El mantenimiento ya existe con otros datos.");
            return existing;
        }
        if (cost.HasValue) record.SetExpense(cost.Value, currency, clock.GetUtcNow());
        db.MaintenanceRecords.Add(record);
        var latestMileage = await db.Mileages.Where(x => x.VehicleId == vehicleId).OrderByDescending(x => x.RecordedAt).ThenByDescending(x => x.Id).FirstOrDefaultAsync(ct);
        if (record.Mileage.HasValue && (latestMileage is null || record.Mileage > latestMileage.Mileage))
            db.Mileages.Add(new VehicleMileage(vehicleId, record.Mileage.Value, clock.GetUtcNow()));
        if (intervalMileage.HasValue || intervalMonths.HasValue)
        {
            var schedule = await db.MaintenanceSchedules.SingleOrDefaultAsync(x => x.VehicleId == vehicleId && x.MaintenanceTypeId == record.MaintenanceTypeId, ct);
            var source = schedule?.SourceRecordId is Guid sourceId ? await db.MaintenanceRecords.AsNoTracking().SingleOrDefaultAsync(x => x.Id == sourceId, ct) : null;
            if (schedule is null)
                db.MaintenanceSchedules.Add(new MaintenanceSchedule(Guid.NewGuid(), vehicleId, record.MaintenanceTypeId, record.Id,
                    record.Mileage, record.PerformedOn, intervalMileage, intervalMonths, clock.GetUtcNow()));
            else if (source is null || record.PerformedOn > source.PerformedOn || record.PerformedOn == source.PerformedOn && record.CreatedAt >= source.CreatedAt)
                schedule.Configure(record.Id, record.Mileage, record.PerformedOn, intervalMileage, intervalMonths, clock.GetUtcNow());
        }
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        return (await db.MaintenanceRecords.AsNoTracking().Include(x => x.Expense).Include(x => x.Documents).SingleAsync(x => x.Id == record.Id, ct));
    }

    public async Task<MaintenanceSchedule> ConfigureScheduleAsync(Guid ownerId, Guid vehicleId, Guid maintenanceTypeId,
        int? baseMileage, DateOnly baseDate, int? intervalMileage, int? intervalMonths, CancellationToken ct)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == vehicleId && x.OwnerId == ownerId, ct)
            ?? throw new AppException(404, "vehicle_not_found", "No encontramos el vehículo.");
        var typeExists = await db.MaintenanceTypes.AnyAsync(x => x.Id == maintenanceTypeId, ct);
        if (!typeExists) throw new AppException(400, "maintenance_type_invalid", "El tipo de mantenimiento no es válido.");

        var schedule = await db.MaintenanceSchedules.SingleOrDefaultAsync(x => x.VehicleId == vehicleId && x.MaintenanceTypeId == maintenanceTypeId, ct);
        if (schedule is null)
        {
            schedule = new MaintenanceSchedule(Guid.NewGuid(), vehicleId, maintenanceTypeId, null,
                baseMileage, baseDate, intervalMileage, intervalMonths, clock.GetUtcNow());
            db.MaintenanceSchedules.Add(schedule);
        }
        else
        {
            schedule.Configure(schedule.SourceRecordId, baseMileage, baseDate, intervalMileage, intervalMonths, clock.GetUtcNow());
        }
        await db.SaveChangesAsync(ct);
        return schedule;
    }

    public async Task<IReadOnlyList<(Vehicle Vehicle, MaintenanceSchedule Schedule)>> ListSchedulesAsync(Guid ownerId, Guid? vehicleId, CancellationToken ct)
    {
        var query = db.MaintenanceSchedules.AsNoTracking().Where(x => x.IsActive && db.Vehicles.Any(v => v.Id == x.VehicleId && v.OwnerId == ownerId));
        if (vehicleId.HasValue) query = query.Where(x => x.VehicleId == vehicleId);
        var schedules = await query.ToListAsync(ct);
        var ids = schedules.Select(x => x.VehicleId).Distinct().ToList();
        var vehicles = await db.Vehicles.AsNoTracking().Include(x => x.MileageReadings).Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        return schedules.Select(x => (vehicles[x.VehicleId], x)).ToList();
    }

    public async Task<IReadOnlyList<(Vehicle Vehicle, MaintenanceRecord Record)>> ListExpensesAsync(Guid ownerId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var records = await db.MaintenanceRecords.AsNoTracking().Include(x => x.Expense)
            .Where(x => x.Expense != null && x.PerformedOn >= from && x.PerformedOn <= to && db.Vehicles.Any(v => v.Id == x.VehicleId && v.OwnerId == ownerId))
            .OrderByDescending(x => x.PerformedOn).ToListAsync(ct);
        var ids = records.Select(x => x.VehicleId).Distinct().ToList();
        var vehicles = await db.Vehicles.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        return records.Select(x => (vehicles[x.VehicleId], x)).ToList();
    }

    public Task<string> GetTimeZoneAsync(Guid ownerId, CancellationToken ct) => db.Profiles.AsNoTracking().Where(x => x.Id == ownerId).Select(x => x.TimeZone).SingleAsync(ct);
    public async Task<Document> AddDocumentAsync(Guid ownerId, Guid vehicleId, Guid maintenanceId, Document document, CancellationToken ct)
    {
        var exists = await db.MaintenanceRecords.AnyAsync(x => x.Id == maintenanceId && x.VehicleId == vehicleId && db.Vehicles.Any(v => v.Id == vehicleId && v.OwnerId == ownerId), ct);
        if (!exists) throw new AppException(404, "maintenance_not_found", "No encontramos el mantenimiento.");
        db.Documents.Add(document); await db.SaveChangesAsync(ct); return document;
    }
    public Task<Document?> GetDocumentAsync(Guid ownerId, Guid documentId, CancellationToken ct) => db.Documents.AsNoTracking()
        .SingleOrDefaultAsync(x => x.Id == documentId && db.Vehicles.Any(v => v.Id == x.VehicleId && v.OwnerId == ownerId), ct);
    public async Task DeleteDocumentAsync(Document document, CancellationToken ct) { db.Documents.Remove(document); await db.SaveChangesAsync(ct); }
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
    public async Task DeleteVehicleAsync(Vehicle vehicle, CancellationToken ct) { db.Vehicles.Remove(vehicle); await db.SaveChangesAsync(ct); }
}
