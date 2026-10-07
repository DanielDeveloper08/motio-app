using FluentValidation;

namespace VehicleCare.Application.Catalog;

public sealed record VehicleImageRequest(
    int Year,
    string Make,
    string Model,
    string? Trim = null,
    string? Color = null);

public sealed record VehicleImageResponseDto(
    int Year,
    string Make,
    string Model,
    string? Trim,
    string? Color,
    string? ImageUrl,
    bool HasImage);

public sealed class VehicleImageRequestValidator : AbstractValidator<VehicleImageRequest>
{
    public VehicleImageRequestValidator(TimeProvider timeProvider)
    {
        var currentYear = timeProvider.GetUtcNow().Year;

        RuleFor(x => x.Year)
            .InclusiveBetween(1886, currentYear + 2)
            .WithMessage("Año de vehículo inválido.");

        RuleFor(x => x.Make)
            .NotEmpty().WithMessage("La marca es requerida.")
            .MaximumLength(80).WithMessage("La marca no debe superar los 80 caracteres.")
            .Matches(@"^[a-zA-Z0-9\s\-_]+$").WithMessage("La marca contiene caracteres no permitidos.");

        RuleFor(x => x.Model)
            .NotEmpty().WithMessage("El modelo es requerido.")
            .MaximumLength(100).WithMessage("El modelo no debe superar los 100 caracteres.")
            .Matches(@"^[a-zA-Z0-9\s\-_./]+$").WithMessage("El modelo contiene caracteres no permitidos.");

        RuleFor(x => x.Trim)
            .MaximumLength(80).WithMessage("La versión/trim no debe superar los 80 caracteres.")
            .Matches(@"^[a-zA-Z0-9\s\-_./]*$").WithMessage("El trim contiene caracteres no permitidos.")
            .When(x => !string.IsNullOrWhiteSpace(x.Trim));

        RuleFor(x => x.Color)
            .MaximumLength(50).WithMessage("El color no debe superar los 50 caracteres.")
            .Matches(@"^[a-zA-Z0-9\s\-_]*$").WithMessage("El color contiene caracteres no permitidos.")
            .When(x => !string.IsNullOrWhiteSpace(x.Color));
    }
}
