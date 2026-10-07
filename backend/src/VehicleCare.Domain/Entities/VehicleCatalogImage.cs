namespace VehicleCare.Domain.Entities;

public sealed class VehicleCatalogImage
{
    public Guid Id { get; private set; }
    public string NormalizedKey { get; private set; } = string.Empty;
    public string Make { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public int Year { get; private set; }
    public string? Trim { get; private set; }
    public string? Color { get; private set; }
    public string ImageUrl { get; private set; } = string.Empty;
    public string Provider { get; private set; } = string.Empty;
    public string? ProviderReference { get; private set; }
    public DateTimeOffset RetrievedAt { get; private set; }
    public DateTimeOffset? LastValidatedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private VehicleCatalogImage() { }

    public VehicleCatalogImage(
        Guid id,
        string make,
        string model,
        int year,
        string? trim,
        string? color,
        string imageUrl,
        string provider,
        string? providerReference,
        DateTimeOffset now)
    {
        if (id == Guid.Empty) throw new ArgumentException("Identificador inválido.", nameof(id));
        if (string.IsNullOrWhiteSpace(make)) throw new ArgumentException("Marca requerida.", nameof(make));
        if (string.IsNullOrWhiteSpace(model)) throw new ArgumentException("Modelo requerido.", nameof(model));
        if (year < 1886 || year > now.Year + 2) throw new ArgumentException("Año inválido.", nameof(year));
        if (string.IsNullOrWhiteSpace(imageUrl)) throw new ArgumentException("URL de imagen requerida.", nameof(imageUrl));
        if (string.IsNullOrWhiteSpace(provider)) throw new ArgumentException("Proveedor requerido.", nameof(provider));

        Id = id;
        Make = make.Trim();
        Model = model.Trim();
        Year = year;
        Trim = string.IsNullOrWhiteSpace(trim) ? null : trim.Trim();
        Color = string.IsNullOrWhiteSpace(color) ? null : color.Trim();
        NormalizedKey = BuildNormalizedKey(year, Make, Model, Trim, Color);
        ImageUrl = imageUrl.Trim();
        Provider = provider.Trim();
        ProviderReference = string.IsNullOrWhiteSpace(providerReference) ? null : providerReference.Trim();
        RetrievedAt = CreatedAt = UpdatedAt = now;
    }

    public static string BuildNormalizedKey(int year, string make, string model, string? trim, string? color = null)
    {
        var cleanMake = (make ?? string.Empty).Trim().ToLowerInvariant();
        var cleanModel = (model ?? string.Empty).Trim().ToLowerInvariant();
        var cleanTrim = string.IsNullOrWhiteSpace(trim) ? "default" : trim.Trim().ToLowerInvariant();
        var cleanColor = string.IsNullOrWhiteSpace(color) ? "default" : color.Trim().ToLowerInvariant();
        return $"{year}|{cleanMake}|{cleanModel}|{cleanTrim}|{cleanColor}";
    }

    public void MarkValidated(DateTimeOffset now)
    {
        LastValidatedAt = now;
        UpdatedAt = now;
    }
}
