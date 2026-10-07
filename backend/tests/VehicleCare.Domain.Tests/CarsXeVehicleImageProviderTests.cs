using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VehicleCare.Application.Catalog;
using VehicleCare.Infrastructure.Catalog;
using Xunit;

namespace VehicleCare.Domain.Tests;

public sealed class CarsXeVehicleImageProviderTests
{
    [Fact]
    public async Task GetImageAsync_WhenCarsXeReturnsValidImagesJson_ReturnsSuccessWithHttpsUrl()
    {
        // Arrange
        var jsonResponse = """
        {
            "success": true,
            "images": [
                {
                    "link": "https://cdn.carsxe.com/images/mazda/cx-5/2022/front.jpg",
                    "source": "CarsXE CDN"
                }
            ]
        }
        """;

        var handler = new MockHttpMessageHandler(HttpStatusCode.OK, jsonResponse);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.carsxe.com/") };
        var options = Options.Create(new CarsXeOptions { Enabled = true, ApiKey = "test-key-123" });
        var monitor = new TestOptionsMonitor<CarsXeOptions>(options.Value);

        var provider = new CarsXeVehicleImageProvider(httpClient, monitor, NullLogger<CarsXeVehicleImageProvider>.Instance);

        // Act
        var result = await provider.GetImageAsync(2022, "Mazda", "CX-5", null, null);

        // Assert
        Assert.Equal(VehicleImageProviderStatus.Success, result.Status);
        Assert.Equal("https://cdn.carsxe.com/images/mazda/cx-5/2022/front.jpg", result.ImageUrl);
    }

    [Fact]
    public async Task GetImageAsync_WhenCarsXeReturns404_ReturnsNotFoundResult()
    {
        // Arrange
        var handler = new MockHttpMessageHandler(HttpStatusCode.NotFound, "{\"message\":\"No image found\"}");
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.carsxe.com/") };
        var monitor = new TestOptionsMonitor<CarsXeOptions>(new CarsXeOptions { Enabled = true, ApiKey = "test-key-123" });

        var provider = new CarsXeVehicleImageProvider(httpClient, monitor, NullLogger<CarsXeVehicleImageProvider>.Instance);

        // Act
        var result = await provider.GetImageAsync(2022, "Mazda", "CX-5", null, null);

        // Assert
        Assert.Equal(VehicleImageProviderStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task GetImageAsync_WhenCarsXeReturns429_ReturnsRateLimitedResult()
    {
        // Arrange
        var handler = new MockHttpMessageHandler(HttpStatusCode.TooManyRequests, "{\"error\":\"Rate limit exceeded\"}");
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.carsxe.com/") };
        var monitor = new TestOptionsMonitor<CarsXeOptions>(new CarsXeOptions { Enabled = true, ApiKey = "test-key-123" });

        var provider = new CarsXeVehicleImageProvider(httpClient, monitor, NullLogger<CarsXeVehicleImageProvider>.Instance);

        // Act
        var result = await provider.GetImageAsync(2022, "Mazda", "CX-5", null, null);

        // Assert
        Assert.Equal(VehicleImageProviderStatus.RateLimited, result.Status);
    }

    [Fact]
    public async Task GetImageAsync_WhenDisabledInOptions_ReturnsDisabledResultWithoutCallingHttp()
    {
        // Arrange
        var handler = new MockHttpMessageHandler(HttpStatusCode.OK, "{}");
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.carsxe.com/") };
        var monitor = new TestOptionsMonitor<CarsXeOptions>(new CarsXeOptions { Enabled = false, ApiKey = "test-key-123" });

        var provider = new CarsXeVehicleImageProvider(httpClient, monitor, NullLogger<CarsXeVehicleImageProvider>.Instance);

        // Act
        var result = await provider.GetImageAsync(2022, "Mazda", "CX-5", null, null);

        // Assert
        Assert.Equal(VehicleImageProviderStatus.Disabled, result.Status);
        Assert.Equal(0, handler.RequestCount);
    }

    private sealed class MockHttpMessageHandler(HttpStatusCode statusCode, string content) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(content, System.Text.Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        }
    }

    private sealed class TestOptionsMonitor<T>(T currentValue) : IOptionsMonitor<T>
    {
        public T CurrentValue => currentValue;
        public T Get(string? name) => currentValue;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
