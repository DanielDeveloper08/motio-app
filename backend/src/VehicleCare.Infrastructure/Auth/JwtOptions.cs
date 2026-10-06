namespace VehicleCare.Infrastructure.Auth;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "Motio";
    public string Audience { get; set; } = "Motio.iOS";
    public string SigningKey { get; set; } = "";
    public int AccessMinutes { get; set; } = 10;
    public int RefreshDays { get; set; } = 30;
}
