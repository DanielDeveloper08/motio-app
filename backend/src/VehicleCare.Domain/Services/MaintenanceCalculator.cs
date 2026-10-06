using VehicleCare.Domain.Entities;

namespace VehicleCare.Domain.Services;

public sealed record MaintenanceEvaluation(MaintenanceStatus Status, int? DueMileage, DateOnly? DueDate,
    int? RemainingMileage, int? RemainingDays, double Urgency);

public static class MaintenanceCalculator
{
    public const int DueSoonKilometers = 500;
    public const int DueSoonDays = 30;

    public static MaintenanceEvaluation Evaluate(MaintenanceSchedule schedule, int? currentMileage, DateOnly today)
    {
        var dueMileage = schedule.IntervalMileage.HasValue ? schedule.BaseMileage + schedule.IntervalMileage : null;
        DateOnly? dueDate = schedule.IntervalMonths.HasValue ? schedule.BaseDate.AddMonths(schedule.IntervalMonths.Value) : null;
        int? remainingMileage = dueMileage.HasValue && currentMileage.HasValue ? dueMileage - currentMileage : null;
        int? remainingDays = dueDate.HasValue ? dueDate.Value.DayNumber - today.DayNumber : null;
        var canEvaluateMileage = !dueMileage.HasValue || currentMileage.HasValue;
        if (!canEvaluateMileage && !dueDate.HasValue)
            return new(MaintenanceStatus.Unknown, dueMileage, dueDate, null, null, double.NegativeInfinity);
        if (remainingMileage <= 0 || remainingDays <= 0)
            return new(MaintenanceStatus.Overdue, dueMileage, dueDate, remainingMileage, remainingDays,
                Math.Max(OverdueRatio(remainingMileage, DueSoonKilometers), OverdueRatio(remainingDays, DueSoonDays)));
        if (remainingMileage <= DueSoonKilometers || remainingDays <= DueSoonDays)
            return new(MaintenanceStatus.DueSoon, dueMileage, dueDate, remainingMileage, remainingDays,
                Math.Max(Proximity(remainingMileage, DueSoonKilometers), Proximity(remainingDays, DueSoonDays)));
        return new(MaintenanceStatus.UpToDate, dueMileage, dueDate, remainingMileage, remainingDays,
            Math.Max(Proximity(remainingMileage, DueSoonKilometers), Proximity(remainingDays, DueSoonDays)));
    }

    private static double Proximity(int? remaining, int window) => remaining.HasValue ? 1d - (double)remaining.Value / window : double.NegativeInfinity;
    private static double OverdueRatio(int? remaining, int window) => remaining <= 0 ? 1d + Math.Abs((double)remaining!.Value / window) : double.NegativeInfinity;
}
