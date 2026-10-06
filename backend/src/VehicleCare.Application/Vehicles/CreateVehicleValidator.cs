using FluentValidation;

namespace VehicleCare.Application.Vehicles;

public sealed class CreateVehicleValidator : AbstractValidator<CreateVehicleRequest>
{
    public CreateVehicleValidator(TimeProvider clock)
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.FuelType).IsInEnum();
        RuleFor(x => x.Brand).MaximumLength(80);
        RuleFor(x => x.Model).MaximumLength(100);
        RuleFor(x => x.Engine).MaximumLength(80);
        RuleFor(x => x.Plate).MaximumLength(20);
        RuleFor(x => x.Nickname).MaximumLength(80);
        RuleFor(x => x.Year).InclusiveBetween(1886, clock.GetUtcNow().Year + 1).When(x => x.Year.HasValue);
        RuleFor(x => x.InitialMileage).InclusiveBetween(0, 10_000_000).When(x => x.InitialMileage.HasValue);
        RuleFor(x => x.AcquiredOn).LessThanOrEqualTo(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.AddDays(1)))
            .When(x => x.AcquiredOn.HasValue);
    }
}
