using FluentValidation;

namespace VehicleCare.Application.Auth;

public sealed class RegisterValidator : AbstractValidator<RegisterRequest>
{
    public RegisterValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(12).MaximumLength(128);
        RuleFor(x => x.TimeZone).NotEmpty().Must(IsTimeZone).WithMessage("Zona horaria inválida.");
    }
    private static bool IsTimeZone(string zone) => !string.IsNullOrWhiteSpace(zone)
        && TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _);
}

public sealed class LoginValidator : AbstractValidator<LoginRequest>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class RefreshValidator : AbstractValidator<RefreshRequest>
{
    public RefreshValidator() => RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(256);
}
