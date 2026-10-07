using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VehicleCare.Application.Catalog;

namespace VehicleCare.Infrastructure.Catalog;

public sealed class CarsXeVehicleImageProvider : IVehicleImageProvider
{
    private readonly HttpClient _httpClient;
    private readonly IOptionsMonitor<CarsXeOptions> _options;
    private readonly ILogger<CarsXeVehicleImageProvider> _logger;

    public string ProviderName => "CarsXE";

    public CarsXeVehicleImageProvider(
        HttpClient httpClient,
        IOptionsMonitor<CarsXeOptions> options,
        ILogger<CarsXeVehicleImageProvider> logger)
    {
        _httpClient = httpClient;
        _options = options;
        _logger = logger;
    }

    public async Task<VehicleImageProviderResult> GetImageAsync(
        int year,
        string make,
        string model,
        string? trim,
        string? color,
        CancellationToken ct = default)
    {
        var options = _options.CurrentValue;
        if (!options.Enabled || string.IsNullOrWhiteSpace(options.ApiKey))
        {
            _logger.LogInformation("CarsXE provider is disabled or missing API key.");
            return VehicleImageProviderResult.DisabledResult();
        }

        try
        {
            var queryParams = new List<string>
            {
                $"key={Uri.EscapeDataString(options.ApiKey)}",
                $"make={Uri.EscapeDataString(make)}",
                $"model={Uri.EscapeDataString(model)}",
                $"year={year}"
            };

            if (!string.IsNullOrWhiteSpace(trim))
            {
                queryParams.Add($"trim={Uri.EscapeDataString(trim)}");
            }

            var requestUri = $"images?{string.Join("&", queryParams)}";

            using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                _logger.LogWarning("CarsXE API returned 429 Too Many Requests.");
                return VehicleImageProviderResult.RateLimitedResult("Rate limit exceeded on CarsXE.");
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogInformation("CarsXE API returned 404 for Make: {Make}, Model: {Model}, Year: {Year}.", make, model, year);
                return VehicleImageProviderResult.NotFoundResult();
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("CarsXE API returned non-success status code {StatusCode} for Make: {Make}, Model: {Model}, Year: {Year}.",
                    response.StatusCode, make, model, year);
                return VehicleImageProviderResult.FailureResult($"CarsXE returned HTTP {(int)response.StatusCode}");
            }

            await using var contentStream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(contentStream, cancellationToken: ct);

            var imageUrl = ExtractFirstImageUrl(doc.RootElement);
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                _logger.LogInformation("CarsXE returned 200 OK but no valid image URL was found in payload for {Make} {Model} {Year}.", make, model, year);
                return VehicleImageProviderResult.NotFoundResult();
            }

            // Validar que sea una URL HTTPS válida
            if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var uriResult) || uriResult.Scheme != Uri.UriSchemeHttps)
            {
                _logger.LogWarning("CarsXE returned an insecure or invalid image URL: {Url}", imageUrl);
                return VehicleImageProviderResult.FailureResult("Invalid image URL returned by provider.");
            }

            return VehicleImageProviderResult.SuccessResult(imageUrl, providerReference: $"carsxe:{year}:{make}:{model}");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("CarsXE API request timed out for Make: {Make}, Model: {Model}, Year: {Year}.", make, model, year);
            return VehicleImageProviderResult.FailureResult("Timeout requesting CarsXE API.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while communicating with CarsXE for Make: {Make}, Model: {Model}, Year: {Year}.", make, model, year);
            return VehicleImageProviderResult.FailureResult(ex.Message);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON parsing error for CarsXE response for Make: {Make}, Model: {Model}, Year: {Year}.", make, model, year);
            return VehicleImageProviderResult.FailureResult("Error parsing CarsXE response JSON.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in CarsXeVehicleImageProvider for Make: {Make}, Model: {Model}, Year: {Year}.", make, model, year);
            return VehicleImageProviderResult.FailureResult(ex.Message);
        }
    }

    private static string? ExtractFirstImageUrl(JsonElement root)
    {
        // 1. Buscar en root["images"]
        if (root.TryGetProperty("images", out var imagesElement))
        {
            var url = GetFirstUrlFromArray(imagesElement);
            if (!string.IsNullOrWhiteSpace(url)) return url;
        }

        // 2. Buscar en root["data"]["images"]
        if (root.TryGetProperty("data", out var dataElement) && dataElement.ValueKind == JsonValueKind.Object)
        {
            if (dataElement.TryGetProperty("images", out var dataImagesElement))
            {
                var url = GetFirstUrlFromArray(dataImagesElement);
                if (!string.IsNullOrWhiteSpace(url)) return url;
            }
        }

        // 3. Si root es directamente un array
        if (root.ValueKind == JsonValueKind.Array)
        {
            var url = GetFirstUrlFromArray(root);
            if (!string.IsNullOrWhiteSpace(url)) return url;
        }

        // 4. Buscar propiedades directas "imageUrl", "link", "url"
        if (root.TryGetProperty("imageUrl", out var directUrlProp) && directUrlProp.ValueKind == JsonValueKind.String)
            return directUrlProp.GetString();
        if (root.TryGetProperty("link", out var directLinkProp) && directLinkProp.ValueKind == JsonValueKind.String)
            return directLinkProp.GetString();
        if (root.TryGetProperty("url", out var directUrl2Prop) && directUrl2Prop.ValueKind == JsonValueKind.String)
            return directUrl2Prop.GetString();

        return null;
    }

    private static string? GetFirstUrlFromArray(JsonElement arrayElement)
    {
        if (arrayElement.ValueKind != JsonValueKind.Array) return null;

        foreach (var item in arrayElement.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                var str = item.GetString();
                if (!string.IsNullOrWhiteSpace(str)) return str;
            }
            else if (item.ValueKind == JsonValueKind.Object)
            {
                if (item.TryGetProperty("link", out var linkProp) && linkProp.ValueKind == JsonValueKind.String)
                {
                    var link = linkProp.GetString();
                    if (!string.IsNullOrWhiteSpace(link)) return link;
                }
                if (item.TryGetProperty("url", out var urlProp) && urlProp.ValueKind == JsonValueKind.String)
                {
                    var url = urlProp.GetString();
                    if (!string.IsNullOrWhiteSpace(url)) return url;
                }
                if (item.TryGetProperty("imageUrl", out var imgUrlProp) && imgUrlProp.ValueKind == JsonValueKind.String)
                {
                    var imgUrl = imgUrlProp.GetString();
                    if (!string.IsNullOrWhiteSpace(imgUrl)) return imgUrl;
                }
            }
        }

        return null;
    }
}
