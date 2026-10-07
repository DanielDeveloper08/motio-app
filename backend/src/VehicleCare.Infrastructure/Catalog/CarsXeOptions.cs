namespace VehicleCare.Infrastructure.Catalog;

public sealed class CarsXeOptions
{
    public const string SectionName = "CarsXe";

    public bool Enabled { get; set; } = true;
    public string BaseUrl { get; set; } = "https://api.carsxe.com";
    public string ApiKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 8;
}
