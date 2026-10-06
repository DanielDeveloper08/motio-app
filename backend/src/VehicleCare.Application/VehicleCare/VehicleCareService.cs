using FluentValidation;
using VehicleCare.Application.Common;
using VehicleCare.Application.Vehicles;
using VehicleCare.Domain.Entities;
using VehicleCare.Domain.Services;

namespace VehicleCare.Application.VehicleCare;

public sealed class VehicleCareService(IVehicleCareRepository repository, IVehicleRepository vehicles,
    IValidator<UpdateVehicleRequest> updateValidator, IValidator<AddMileageRequest> mileageValidator,
    IValidator<CreateMaintenanceRequest> maintenanceValidator, IValidator<ConfigureScheduleRequest> scheduleValidator,
    IDocumentStorage storage, TimeProvider clock)
{
    public async Task<VehicleDto> UpdateVehicleAsync(Guid ownerId, Guid id, UpdateVehicleRequest request, CancellationToken ct)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);
        var vehicle = await OwnedVehicle(ownerId, id, true, ct);
        vehicle.Update(request.Type, request.Brand, request.Model, request.Year, request.Engine, request.Plate,
            request.Nickname, request.FuelType, request.AcquiredOn, clock.GetUtcNow());
        await repository.SaveAsync(ct);
        return (await vehicles.FindAsync(ownerId, id, ct))!;
    }

    public async Task DeleteVehicleAsync(Guid ownerId, Guid id, CancellationToken ct)
    {
        var vehicle = await OwnedVehicle(ownerId, id, true, ct);
        if (vehicle.PhotoKey is not null)
        {
            await storage.DeleteAsync(vehicle.PhotoKey, ct);
        }
        await repository.DeleteVehicleAsync(vehicle, ct);
    }

    public async Task<IReadOnlyList<MileageHistoryDto>> ListMileageAsync(Guid ownerId, Guid id, CancellationToken ct)
    {
        await OwnedVehicle(ownerId, id, false, ct);
        return (await repository.ListMileageAsync(ownerId, id, ct)).Select(x => new MileageHistoryDto(x.Id, x.Mileage, x.RecordedAt)).ToList();
    }

    public async Task<MileageHistoryDto> AddMileageAsync(Guid ownerId, Guid id, AddMileageRequest request, CancellationToken ct)
    {
        await mileageValidator.ValidateAndThrowAsync(request, ct);
        var reading = await repository.AddMileageAsync(ownerId, id, request.Mileage, request.RecordedAt ?? clock.GetUtcNow(), ct);
        return new(reading.Id, reading.Mileage, reading.RecordedAt);
    }

    public async Task<IReadOnlyList<MaintenanceTypeDto>> ListTypesAsync(CancellationToken ct) =>
        (await repository.ListMaintenanceTypesAsync(ct)).Select(MapType).ToList();

    public async Task<IReadOnlyList<MaintenanceRecordDto>> ListMaintenanceAsync(Guid ownerId, Guid id, CancellationToken ct)
    {
        await OwnedVehicle(ownerId, id, false, ct);
        var types = (await repository.ListMaintenanceTypesAsync(ct)).ToDictionary(x => x.Id);
        return (await repository.ListMaintenanceAsync(ownerId, id, ct)).Select(x => MapRecord(x, types[x.MaintenanceTypeId])).ToList();
    }

    public async Task<MaintenanceRecordDto> GetMaintenanceAsync(Guid ownerId, Guid vehicleId, Guid id, CancellationToken ct)
    {
        var record = await repository.GetMaintenanceAsync(ownerId, vehicleId, id, ct)
            ?? throw new AppException(404, "maintenance_not_found", "No encontramos el mantenimiento.");
        var type = (await repository.ListMaintenanceTypesAsync(ct)).Single(x => x.Id == record.MaintenanceTypeId);
        return MapRecord(record, type);
    }

    public async Task<MaintenanceRecordDto> AddMaintenanceAsync(Guid ownerId, Guid vehicleId, CreateMaintenanceRequest request, CancellationToken ct)
    {
        await maintenanceValidator.ValidateAndThrowAsync(request, ct);
        var vehicle = await OwnedVehicle(ownerId, vehicleId, false, ct);
        var types = await repository.ListMaintenanceTypesAsync(ct);
        var type = types.SingleOrDefault(x => x.Id == request.MaintenanceTypeId)
            ?? throw new AppException(400, "maintenance_type_invalid", "El tipo de mantenimiento no es válido.");
        if (!type.SupportsOilDetails && (!string.IsNullOrWhiteSpace(request.OilType) || !string.IsNullOrWhiteSpace(request.OilBrand)))
            throw new AppException(400, "oil_details_not_supported", "Este mantenimiento no admite datos de aceite.");
        var current = vehicle.MileageReadings.OrderByDescending(x => x.RecordedAt).ThenByDescending(x => x.Id).FirstOrDefault()?.Mileage;
        var record = new MaintenanceRecord(request.Id, vehicleId, request.MaintenanceTypeId, request.PerformedOn,
            request.Mileage, request.Workshop, request.Notes, request.OilType, request.OilBrand, clock.GetUtcNow());
        var saved = await repository.AddMaintenanceAsync(ownerId, vehicleId, record, request.Currency ?? "USD", request.Cost,
            request.NextIntervalMileage, request.NextIntervalMonths, ct);
        return MapRecord(saved, type);
    }

    public async Task<IReadOnlyList<ScheduleDto>> ListSchedulesAsync(Guid ownerId, Guid? vehicleId, CancellationToken ct)
    {
        if (vehicleId.HasValue) await OwnedVehicle(ownerId, vehicleId.Value, false, ct);
        var types = (await repository.ListMaintenanceTypesAsync(ct)).ToDictionary(x => x.Id);
        var today = await TodayFor(ownerId, ct);
        return (await repository.ListSchedulesAsync(ownerId, vehicleId, ct)).Select(x => MapSchedule(x.Vehicle, x.Schedule,
            types[x.Schedule.MaintenanceTypeId], today)).OrderBy(x => StatusOrder(x.Status)).ThenByDescending(x => x.Urgency).ToList();
    }

    public async Task<ScheduleDto> ConfigureScheduleAsync(Guid ownerId, Guid vehicleId, Guid maintenanceTypeId, ConfigureScheduleRequest request, CancellationToken ct)
    {
        await scheduleValidator.ValidateAndThrowAsync(request, ct);
        var vehicle = await OwnedVehicle(ownerId, vehicleId, false, ct);
        var types = (await repository.ListMaintenanceTypesAsync(ct)).ToDictionary(x => x.Id);
        if (!types.TryGetValue(maintenanceTypeId, out var type))
            throw new AppException(400, "maintenance_type_invalid", "El tipo de mantenimiento no es válido.");

        var today = await TodayFor(ownerId, ct);
        var baseDate = request.BaseDate ?? today;
        var schedule = await repository.ConfigureScheduleAsync(ownerId, vehicleId, maintenanceTypeId,
            request.BaseMileage, baseDate, request.IntervalMileage, request.IntervalMonths, ct);
        return MapSchedule(vehicle, schedule, type, today);
    }

    public async Task<VehicleDashboardDto> DashboardAsync(Guid ownerId, Guid vehicleId, CancellationToken ct)
    {
        var vehicle = await OwnedVehicle(ownerId, vehicleId, false, ct);
        var dto = (await vehicles.FindAsync(ownerId, vehicleId, ct))!;
        var schedules = await ListSchedulesAsync(ownerId, vehicleId, ct);
        var overdue = schedules.Where(x => x.Status == MaintenanceStatus.Overdue).ToList();
        var upcoming = schedules.Where(x => x.Status is MaintenanceStatus.DueSoon or MaintenanceStatus.UpToDate).ToList();
        var overall = overdue.Count > 0 ? MaintenanceStatus.Overdue : schedules.Any(x => x.Status == MaintenanceStatus.DueSoon)
            ? MaintenanceStatus.DueSoon : schedules.Count == 0 ? MaintenanceStatus.Unknown : MaintenanceStatus.UpToDate;
        var coverage = schedules.Count == 0 ? "noSchedules" : schedules.Any(x => x.Status == MaintenanceStatus.Unknown) ? "incomplete" : "complete";
        var today = await TodayFor(ownerId, ct);
        var expenses = await ExpenseSummaryAsync(ownerId, vehicleId, new DateOnly(today.Year, 1, 1), today, ct);
        return new(dto, overall, coverage, schedules.FirstOrDefault(), upcoming, overdue, expenses, clock.GetUtcNow());
    }

    public async Task<ExpenseSummaryDto> ExpenseSummaryAsync(Guid ownerId, Guid? vehicleId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var rows = await repository.ListExpensesAsync(ownerId, from, to, ct);
        if (vehicleId.HasValue) rows = rows.Where(x => x.Vehicle.Id == vehicleId.Value).ToList();
        var totals = rows.Where(x => x.Record.Expense is not null).GroupBy(x => x.Record.Expense!.Currency)
            .ToDictionary(x => x.Key, x => x.Sum(y => y.Record.Expense!.Amount));
        var types = (await repository.ListMaintenanceTypesAsync(ct)).ToDictionary(x => x.Id);
        var category = rows.Where(x => x.Record.Expense is not null).GroupBy(x => types[x.Record.MaintenanceTypeId].Name)
            .ToDictionary(x => x.Key, x => x.Sum(y => y.Record.Expense!.Amount));
        return new(from, to, totals, category);
    }

    public async Task<IReadOnlyList<ExpenseItemDto>> ListExpensesAsync(Guid ownerId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var types = (await repository.ListMaintenanceTypesAsync(ct)).ToDictionary(x => x.Id);
        return (await repository.ListExpensesAsync(ownerId, from, to, ct)).Where(x => x.Record.Expense is not null)
            .Select(x => new ExpenseItemDto(x.Record.Expense!.Id, x.Vehicle.Id, VehicleName(x.Vehicle),
                types[x.Record.MaintenanceTypeId].Name, x.Record.PerformedOn, x.Record.Expense.Amount, x.Record.Expense.Currency)).ToList();
    }

    private async Task<Vehicle> OwnedVehicle(Guid ownerId, Guid id, bool tracking, CancellationToken ct) =>
        await repository.GetVehicleAsync(ownerId, id, tracking, ct) ?? throw new AppException(404, "vehicle_not_found", "No encontramos el vehículo.");

    private async Task<DateOnly> TodayFor(Guid ownerId, CancellationToken ct)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(await repository.GetTimeZoneAsync(ownerId, ct));
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
    }

    private static MaintenanceTypeDto MapType(MaintenanceType x) => new(x.Id, x.Code, x.Name, x.Symbol, x.SupportsOilDetails);
    private static MaintenanceRecordDto MapRecord(MaintenanceRecord x, MaintenanceType type) => new(x.Id, MapType(type),
        x.PerformedOn, x.Mileage, x.Expense is null ? null : new MoneyDto(x.Expense.Amount, x.Expense.Currency), x.Workshop,
        x.Notes, x.OilType, x.OilBrand, x.Documents.Select(d => new DocumentDto(d.Id, d.FileName, d.ContentType, d.Size, d.CreatedAt)).ToList(), x.CreatedAt);
    private static ScheduleDto MapSchedule(Vehicle v, MaintenanceSchedule s, MaintenanceType type, DateOnly today)
    {
        var mileage = v.MileageReadings.OrderByDescending(x => x.RecordedAt).ThenByDescending(x => x.Id).FirstOrDefault()?.Mileage;
        var e = MaintenanceCalculator.Evaluate(s, mileage, today);
        return new(s.Id, v.Id, VehicleName(v), MapType(type), e.Status, e.DueMileage, e.DueDate,
            e.RemainingMileage, e.RemainingDays, e.Urgency, s.IntervalMileage, s.IntervalMonths);
    }
    private static string VehicleName(Vehicle v) => !string.IsNullOrWhiteSpace(v.Nickname) ? v.Nickname :
        string.Join(' ', new[] { v.Brand, v.Model }.Where(x => !string.IsNullOrWhiteSpace(x))) is { Length: > 0 } value ? value : v.Type switch
        { VehicleType.Car => "Mi auto", VehicleType.Motorcycle => "Mi moto", _ => "Mi vehículo" };
    private static int StatusOrder(MaintenanceStatus status) => status switch
    { MaintenanceStatus.Overdue => 0, MaintenanceStatus.DueSoon => 1, MaintenanceStatus.UpToDate => 2, _ => 3 };
}
