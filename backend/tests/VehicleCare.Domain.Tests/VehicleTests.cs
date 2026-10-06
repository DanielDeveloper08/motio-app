using VehicleCare.Domain.Entities;
using VehicleCare.Application.Vehicles;
using Xunit;

namespace VehicleCare.Domain.Tests;

public sealed class VehicleTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 5, 12, 0, 0, TimeSpan.Zero);
    private static Vehicle Create(int? mileage) => new(Guid.NewGuid(), Guid.NewGuid(), VehicleType.Car,
        " Mazda ", "CX-5", 2022, null, null, " ", FuelType.Gasoline, null, mileage, Now);

    [Fact]
    public void UnknownMileageIsNotZero()
    {
        var vehicle = Create(null);
        Assert.Empty(vehicle.MileageReadings);
        Assert.Equal("Mazda", vehicle.Brand);
        Assert.Null(vehicle.Nickname);
    }

    [Fact]
    public void InitialReadingBelongsToVehicle()
    {
        var vehicle = Create(42350);
        var reading = Assert.Single(vehicle.MileageReadings);
        Assert.Equal(vehicle.Id, reading.VehicleId);
        Assert.Equal(42350, reading.Mileage);
        Assert.Equal(Now, reading.RecordedAt);
    }

    [Fact]
    public void NegativeMileageIsRejectedByDomain() => Assert.Throws<ArgumentOutOfRangeException>(() => Create(-1));

    [Theory]
    [InlineData(-1)]
    [InlineData(10000001)]
    public void MileageOutsideSupportedRangeFailsValidation(int mileage)
    {
        var request = new CreateVehicleRequest(Guid.NewGuid(), VehicleType.Car, null, null, null, null, null,
            null, FuelType.Unknown, null, mileage);
        Assert.False(new CreateVehicleValidator(TimeProvider.System).Validate(request).IsValid);
    }
}
