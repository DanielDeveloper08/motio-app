using VehicleCare.Domain.Entities;

namespace VehicleCare.Application.VehicleCare;

public sealed record UpdateVehicleRequest(VehicleType Type, string? Brand, string? Model, int? Year,
    string? Engine, string? Plate, string? Nickname, FuelType FuelType, DateOnly? AcquiredOn);
public sealed record AddMileageRequest(int Mileage, DateTimeOffset? RecordedAt);
public sealed record MileageHistoryDto(Guid Id, int Mileage, DateTimeOffset RecordedAt);
public sealed record MaintenanceTypeDto(Guid Id, string Code, string Name, string Symbol, bool SupportsOilDetails);
public sealed record MoneyDto(decimal Amount, string Currency);
public sealed record CreateMaintenanceRequest(Guid Id, Guid MaintenanceTypeId, DateOnly PerformedOn, int? Mileage,
    decimal? Cost, string? Currency, string? Workshop, string? Notes, string? OilType, string? OilBrand,
    int? NextIntervalMileage, int? NextIntervalMonths);
public sealed record DocumentDto(Guid Id, string FileName, string ContentType, long Size, DateTimeOffset CreatedAt);
public sealed record MaintenanceRecordDto(Guid Id, MaintenanceTypeDto Type, DateOnly PerformedOn, int? Mileage,
    MoneyDto? Cost, string? Workshop, string? Notes, string? OilType, string? OilBrand,
    IReadOnlyList<DocumentDto> Documents, DateTimeOffset CreatedAt);
public sealed record ScheduleDto(Guid Id, Guid VehicleId, string VehicleName, MaintenanceTypeDto Type,
    MaintenanceStatus Status, int? DueMileage, DateOnly? DueDate, int? RemainingMileage, int? RemainingDays,
    double Urgency, int? IntervalMileage, int? IntervalMonths);
public sealed record ExpenseSummaryDto(DateOnly From, DateOnly To, IReadOnlyDictionary<string, decimal> Totals,
    IReadOnlyDictionary<string, decimal> ByCategory);
public sealed record VehicleDashboardDto(Vehicles.VehicleDto Vehicle, MaintenanceStatus OverallStatus,
    string EvaluationCoverage, ScheduleDto? NextMaintenance, IReadOnlyList<ScheduleDto> UpcomingMaintenance,
    IReadOnlyList<ScheduleDto> OverdueMaintenance, ExpenseSummaryDto ExpenseSummary, DateTimeOffset EvaluatedAt);
public sealed record ExpenseItemDto(Guid Id, Guid VehicleId, string VehicleName, string MaintenanceName,
    DateOnly PerformedOn, decimal Amount, string Currency);
public sealed record ConfigureScheduleRequest(int? BaseMileage, DateOnly? BaseDate, int? IntervalMileage, int? IntervalMonths);

public interface IVehicleCareRepository
{
    Task<Vehicle?> GetVehicleAsync(Guid ownerId, Guid vehicleId, bool tracking, CancellationToken ct);
    Task<IReadOnlyList<VehicleMileage>> ListMileageAsync(Guid ownerId, Guid vehicleId, CancellationToken ct);
    Task<VehicleMileage> AddMileageAsync(Guid ownerId, Guid vehicleId, int mileage, DateTimeOffset recordedAt, CancellationToken ct);
    Task<IReadOnlyList<MaintenanceType>> ListMaintenanceTypesAsync(CancellationToken ct);
    Task<IReadOnlyList<MaintenanceRecord>> ListMaintenanceAsync(Guid ownerId, Guid vehicleId, CancellationToken ct);
    Task<MaintenanceRecord?> GetMaintenanceAsync(Guid ownerId, Guid vehicleId, Guid maintenanceId, CancellationToken ct);
    Task<MaintenanceRecord> AddMaintenanceAsync(Guid ownerId, Guid vehicleId, MaintenanceRecord record,
        string currency, decimal? cost, int? intervalMileage, int? intervalMonths, CancellationToken ct);
    Task<MaintenanceSchedule> ConfigureScheduleAsync(Guid ownerId, Guid vehicleId, Guid maintenanceTypeId,
        int? baseMileage, DateOnly baseDate, int? intervalMileage, int? intervalMonths, CancellationToken ct);
    Task<IReadOnlyList<(Vehicle Vehicle, MaintenanceSchedule Schedule)>> ListSchedulesAsync(Guid ownerId, Guid? vehicleId, CancellationToken ct);
    Task<IReadOnlyList<(Vehicle Vehicle, MaintenanceRecord Record)>> ListExpensesAsync(Guid ownerId, DateOnly from, DateOnly to, CancellationToken ct);
    Task<string> GetTimeZoneAsync(Guid ownerId, CancellationToken ct);
    Task<Document> AddDocumentAsync(Guid ownerId, Guid vehicleId, Guid maintenanceId, Document document, CancellationToken ct);
    Task<Document?> GetDocumentAsync(Guid ownerId, Guid documentId, CancellationToken ct);
    Task DeleteDocumentAsync(Document document, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task DeleteVehicleAsync(Vehicle vehicle, CancellationToken ct);
}

public interface IDocumentStorage
{
    Task<string> SaveAsync(Stream source, string extension, CancellationToken ct);
    Task<Stream> OpenReadAsync(string key, CancellationToken ct);
    Task DeleteAsync(string key, CancellationToken ct);
}
