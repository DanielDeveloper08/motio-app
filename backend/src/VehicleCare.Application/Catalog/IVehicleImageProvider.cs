namespace VehicleCare.Application.Catalog;

public enum VehicleImageProviderStatus
{
    Success,
    NotFound,
    RateLimited,
    Failure,
    Disabled
}

public sealed record VehicleImageProviderResult(
    VehicleImageProviderStatus Status,
    string? ImageUrl = null,
    string? ProviderReference = null,
    string? ErrorMessage = null)
{
    public static VehicleImageProviderResult SuccessResult(string imageUrl, string? providerReference = null) =>
        new(VehicleImageProviderStatus.Success, imageUrl, providerReference);

    public static VehicleImageProviderResult NotFoundResult() =>
        new(VehicleImageProviderStatus.NotFound);

    public static VehicleImageProviderResult RateLimitedResult(string? message = null) =>
        new(VehicleImageProviderStatus.RateLimited, ErrorMessage: message);

    public static VehicleImageProviderResult FailureResult(string? message = null) =>
        new(VehicleImageProviderStatus.Failure, ErrorMessage: message);

    public static VehicleImageProviderResult DisabledResult() =>
        new(VehicleImageProviderStatus.Disabled);
}

public interface IVehicleImageProvider
{
    string ProviderName { get; }
    Task<VehicleImageProviderResult> GetImageAsync(int year, string make, string model, string? trim, string? color, CancellationToken ct = default);
}
