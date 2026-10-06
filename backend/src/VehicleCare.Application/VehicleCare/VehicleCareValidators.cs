using FluentValidation;

namespace VehicleCare.Application.VehicleCare;

public sealed class UpdateVehicleValidator : AbstractValidator<UpdateVehicleRequest>
{
    public UpdateVehicleValidator(TimeProvider clock)
    {
        RuleFor(x => x.Type).IsInEnum(); RuleFor(x => x.FuelType).IsInEnum();
        RuleFor(x => x.Brand).MaximumLength(80); RuleFor(x => x.Model).MaximumLength(100);
        RuleFor(x => x.Engine).MaximumLength(80); RuleFor(x => x.Plate).MaximumLength(20); RuleFor(x => x.Nickname).MaximumLength(80);
        RuleFor(x => x.Year).InclusiveBetween(1886, clock.GetUtcNow().Year + 1).When(x => x.Year.HasValue);
    }
}

public sealed class AddMileageValidator : AbstractValidator<AddMileageRequest>
{
    public AddMileageValidator() => RuleFor(x => x.Mileage).InclusiveBetween(0, 10_000_000);
}

public sealed class CreateMaintenanceValidator : AbstractValidator<CreateMaintenanceRequest>
{
    public CreateMaintenanceValidator(TimeProvider clock)
    {
        RuleFor(x => x.Id).NotEmpty(); RuleFor(x => x.MaintenanceTypeId).NotEmpty();
        RuleFor(x => x.PerformedOn).LessThanOrEqualTo(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.AddDays(1)));
        RuleFor(x => x.Mileage).InclusiveBetween(0, 10_000_000).When(x => x.Mileage.HasValue);
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0).When(x => x.Cost.HasValue);
        RuleFor(x => x.Currency).NotEmpty().Length(3).When(x => x.Cost.HasValue);
        RuleFor(x => x.Workshop).MaximumLength(160); RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.OilType).MaximumLength(80); RuleFor(x => x.OilBrand).MaximumLength(80);
        RuleFor(x => x.NextIntervalMileage).InclusiveBetween(1, 1_000_000).When(x => x.NextIntervalMileage.HasValue);
        RuleFor(x => x.NextIntervalMonths).InclusiveBetween(1, 240).When(x => x.NextIntervalMonths.HasValue);
        RuleFor(x => x.Mileage).NotNull().When(x => x.NextIntervalMileage.HasValue)
            .WithMessage("El intervalo por kilometraje requiere el kilometraje del mantenimiento.");
    }
}

public sealed class ConfigureScheduleValidator : AbstractValidator<ConfigureScheduleRequest>
{
    public ConfigureScheduleValidator()
    {
        RuleFor(x => x.BaseMileage).InclusiveBetween(0, 10_000_000).When(x => x.BaseMileage.HasValue);
        RuleFor(x => x.IntervalMileage).InclusiveBetween(1, 1_000_000).When(x => x.IntervalMileage.HasValue);
        RuleFor(x => x.IntervalMonths).InclusiveBetween(1, 240).When(x => x.IntervalMonths.HasValue);
        RuleFor(x => x.IntervalMonths).NotNull().When(x => !x.IntervalMileage.HasValue)
            .WithMessage("Configura al menos un intervalo por kilómetros o meses.");
        RuleFor(x => x.BaseMileage).NotNull().When(x => x.IntervalMileage.HasValue)
            .WithMessage("El intervalo por kilometraje requiere el kilometraje base.");
    }
}
