using VehicleCare.Domain.Entities;
using VehicleCare.Domain.Services;
using Xunit;

namespace VehicleCare.Domain.Tests;

public sealed class MaintenanceCalculatorTests
{
    private static MaintenanceSchedule Schedule(int? mileage, DateOnly date, int? km, int? months) =>
        new(Guid.NewGuid(), Guid.NewGuid(), MaintenanceCatalog.All[0].Id, null, mileage, date, km, months, DateTimeOffset.UtcNow);

    [Fact]
    public void ExampleProducesExpectedMileageAndDate()
    {
        var result = MaintenanceCalculator.Evaluate(Schedule(42350, new(2026, 10, 4), 5000, 6), 42350, new(2026, 10, 5));
        Assert.Equal(47350, result.DueMileage); Assert.Equal(new DateOnly(2027, 4, 4), result.DueDate);
        Assert.Equal(5000, result.RemainingMileage); Assert.Equal(MaintenanceStatus.UpToDate, result.Status);
    }

    [Theory]
    [InlineData(47349, "2027-04-03", MaintenanceStatus.DueSoon)]
    [InlineData(47350, "2027-04-03", MaintenanceStatus.Overdue)]
    [InlineData(42350, "2027-04-04", MaintenanceStatus.Overdue)]
    public void EitherConditionControlsStatus(int currentMileage, string today, MaintenanceStatus expected)
    {
        var result = MaintenanceCalculator.Evaluate(Schedule(42350, new(2026, 10, 4), 5000, 6), currentMileage, DateOnly.Parse(today));
        Assert.Equal(expected, result.Status);
    }

    [Fact]
    public void CalendarMonthsClampToLastDay()
    {
        var result = MaintenanceCalculator.Evaluate(Schedule(null, new(2027, 1, 31), null, 1), null, new(2027, 2, 1));
        Assert.Equal(new DateOnly(2027, 2, 28), result.DueDate);
    }

    [Fact]
    public void LeapYearIsHandled()
    {
        var result = MaintenanceCalculator.Evaluate(Schedule(null, new(2023, 8, 29), null, 6), null, new(2024, 2, 1));
        Assert.Equal(new DateOnly(2024, 2, 29), result.DueDate);
    }

    [Fact]
    public void MileageOnlyWithoutCurrentReadingIsUnknown()
    {
        var result = MaintenanceCalculator.Evaluate(Schedule(1000, new(2026, 1, 1), 5000, null), null, new(2026, 1, 2));
        Assert.Equal(MaintenanceStatus.Unknown, result.Status);
    }

    [Theory]
    [InlineData(500, MaintenanceStatus.DueSoon)]
    [InlineData(501, MaintenanceStatus.UpToDate)]
    [InlineData(1, MaintenanceStatus.DueSoon)]
    [InlineData(0, MaintenanceStatus.Overdue)]
    [InlineData(-100, MaintenanceStatus.Overdue)]
    public void MileageThresholdsProduceAccurateStatus(int distanceToDue, MaintenanceStatus expected)
    {
        // Base: 10000, Interval: 5000 -> Due: 15000.
        int currentMileage = 15000 - distanceToDue;
        var result = MaintenanceCalculator.Evaluate(Schedule(10000, new(2026, 1, 1), 5000, null), currentMileage, new(2026, 1, 1));
        Assert.Equal(expected, result.Status);
        Assert.Equal(distanceToDue, result.RemainingMileage);
    }

    [Theory]
    [InlineData(30, MaintenanceStatus.DueSoon)]
    [InlineData(31, MaintenanceStatus.UpToDate)]
    [InlineData(1, MaintenanceStatus.DueSoon)]
    [InlineData(0, MaintenanceStatus.Overdue)]
    [InlineData(-5, MaintenanceStatus.Overdue)]
    public void DaysThresholdsProduceAccurateStatus(int daysToDue, MaintenanceStatus expected)
    {
        // Base: 2026-06-01, Interval: 6 months -> Due: 2026-12-01.
        DateOnly today = new DateOnly(2026, 12, 1).AddDays(-daysToDue);
        var result = MaintenanceCalculator.Evaluate(Schedule(null, new(2026, 6, 1), null, 6), null, today);
        Assert.Equal(expected, result.Status);
        Assert.Equal(daysToDue, result.RemainingDays);
    }

    [Fact]
    public void LeapYearFeb29ToNextYearClampsProperly()
    {
        var result = MaintenanceCalculator.Evaluate(Schedule(null, new(2024, 2, 29), null, 12), null, new(2024, 3, 1));
        Assert.Equal(new DateOnly(2025, 2, 28), result.DueDate);
    }

    [Fact]
    public void HeavilyOverdueComputesHigherUrgency()
    {
        var slightlyOverdue = MaintenanceCalculator.Evaluate(Schedule(10000, new(2026, 1, 1), 5000, null), 15100, new(2026, 1, 1));
        var heavilyOverdue = MaintenanceCalculator.Evaluate(Schedule(10000, new(2026, 1, 1), 5000, null), 18000, new(2026, 1, 1));
        Assert.True(heavilyOverdue.Urgency > slightlyOverdue.Urgency);
    }
}
