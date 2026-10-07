using FluentValidation;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using VehicleCare.Application.Catalog;
using VehicleCare.Domain.Entities;
using Xunit;

namespace VehicleCare.Domain.Tests;

public sealed class VehicleImageServiceTests
{
    private readonly InMemoryCatalogRepository _repo = new();
    private readonly FakeImageProvider _provider = new();
    private readonly IMemoryCache _memoryCache = new MemoryCache(new MemoryCacheOptions());
    private readonly TimeProvider _timeProvider = TimeProvider.System;
    private readonly IValidator<VehicleImageRequest> _validator;
    private readonly VehicleImageService _sut;

    public VehicleImageServiceTests()
    {
        _validator = new VehicleImageRequestValidator(_timeProvider);
        _sut = new VehicleImageService(
            _repo,
            _provider,
            _memoryCache,
            _validator,
            _timeProvider,
            NullLogger<VehicleImageService>.Instance);
    }

    [Fact]
    public async Task GetVehicleImageAsync_WhenExistsInDatabase_ReturnsDatabaseResult_WithoutCallingProvider()
    {
        // Arrange
        var entity = new VehicleCatalogImage(
            Guid.NewGuid(),
            "Mazda",
            "CX-5",
            2022,
            null,
            null,
            "https://cdn.example.com/mazda-cx5.jpg",
            "CarsXE",
            "carsxe:2022:mazda:cx-5",
            _timeProvider.GetUtcNow());

        await _repo.AddAsync(entity);

        var request = new VehicleImageRequest(2022, "Mazda", "CX-5");

        // Act
        var result = await _sut.GetVehicleImageAsync(request);

        // Assert
        Assert.True(result.HasImage);
        Assert.Equal("https://cdn.example.com/mazda-cx5.jpg", result.ImageUrl);
        Assert.Equal(0, _provider.CallCount);
    }

    [Fact]
    public async Task GetVehicleImageAsync_WhenInNegativeCache_ReturnsNoImage_WithoutCallingProvider()
    {
        // Arrange
        var request = new VehicleImageRequest(2021, "RareBrand", "ModelX");
        var key = VehicleCatalogImage.BuildNormalizedKey(2021, "RareBrand", "ModelX", null, null);
        _memoryCache.Set($"negative-catalog-img:{key}", "NotFound", TimeSpan.FromMinutes(10));

        // Act
        var result = await _sut.GetVehicleImageAsync(request);

        // Assert
        Assert.False(result.HasImage);
        Assert.Null(result.ImageUrl);
        Assert.Equal(0, _provider.CallCount);
    }

    [Fact]
    public async Task GetVehicleImageAsync_WhenNotInDbNorCache_CallsProvider_AndPersistsImageInDatabase()
    {
        // Arrange
        _provider.ConfiguredResult = VehicleImageProviderResult.SuccessResult("https://cdn.example.com/toyota-corolla.jpg", "ref-123");
        var request = new VehicleImageRequest(2023, "Toyota", "Corolla", Color: "red");

        // Act
        var result = await _sut.GetVehicleImageAsync(request);

        // Assert
        Assert.True(result.HasImage);
        Assert.Equal("https://cdn.example.com/toyota-corolla.jpg", result.ImageUrl);
        Assert.Equal(1, _provider.CallCount);

        var persisted = await _repo.GetByNormalizedKeyAsync(VehicleCatalogImage.BuildNormalizedKey(2023, "Toyota", "Corolla", null, "red"));
        Assert.NotNull(persisted);
        Assert.Equal("https://cdn.example.com/toyota-corolla.jpg", persisted.ImageUrl);
        Assert.Equal("red", persisted.Color);
    }

    [Fact]
    public async Task GetVehicleImageAsync_WhenProviderReturnsNotFound_StoresInNegativeCache_ReturnsNoImage()
    {
        // Arrange
        _provider.ConfiguredResult = VehicleImageProviderResult.NotFoundResult();
        var request = new VehicleImageRequest(2020, "GhostCar", "Phantom");

        // Act
        var result = await _sut.GetVehicleImageAsync(request);

        // Assert
        Assert.False(result.HasImage);
        Assert.Null(result.ImageUrl);
        Assert.Equal(1, _provider.CallCount);

        // Segunda llamada inmediata debe pegar en negative cache y NO llamar al proveedor
        var secondResult = await _sut.GetVehicleImageAsync(request);
        Assert.False(secondResult.HasImage);
        Assert.Equal(1, _provider.CallCount);
    }

    [Fact]
    public async Task GetVehicleImageAsync_WhenProviderReturnsRateLimited_ReturnsNoImage_Gracefully()
    {
        // Arrange
        _provider.ConfiguredResult = VehicleImageProviderResult.RateLimitedResult("Quota exceeded");
        var request = new VehicleImageRequest(2022, "Ford", "Focus");

        // Act
        var result = await _sut.GetVehicleImageAsync(request);

        // Assert
        Assert.False(result.HasImage);
        Assert.Null(result.ImageUrl);
        Assert.Equal(1, _provider.CallCount);
    }

    [Fact]
    public async Task GetVehicleImageAsync_WhenConcurrentRequests_CallsProviderOnlyOnce()
    {
        // Arrange
        _provider.Delay = TimeSpan.FromMilliseconds(50);
        _provider.ConfiguredResult = VehicleImageProviderResult.SuccessResult("https://cdn.example.com/single-flight.jpg");
        var request = new VehicleImageRequest(2024, "Honda", "Civic");

        // Act: 10 peticiones simultáneas
        var tasks = Enumerable.Range(0, 10).Select(_ => _sut.GetVehicleImageAsync(request)).ToArray();
        var results = await Task.WhenAll(tasks);

        // Assert
        Assert.All(results, r =>
        {
            Assert.True(r.HasImage);
            Assert.Equal("https://cdn.example.com/single-flight.jpg", r.ImageUrl);
        });
        Assert.Equal(1, _provider.CallCount);
    }

    [Fact]
    public void BuildNormalizedKey_NormalizesTrimAndCaseCorrectly()
    {
        var key1 = VehicleCatalogImage.BuildNormalizedKey(2022, "  Mazda  ", "CX-5", null, null);
        var key2 = VehicleCatalogImage.BuildNormalizedKey(2022, "mazda", "cx-5", "  ", "");
        var key3 = VehicleCatalogImage.BuildNormalizedKey(2022, "MAZDA", "CX-5", "Touring", "Red");

        Assert.Equal("2022|mazda|cx-5|default|default", key1);
        Assert.Equal("2022|mazda|cx-5|default|default", key2);
        Assert.Equal("2022|mazda|cx-5|touring|red", key3);
    }

    [Fact]
    public async Task Validation_ThrowsOnInvalidYear()
    {
        var request = new VehicleImageRequest(1800, "Mazda", "3");
        await Assert.ThrowsAsync<ValidationException>(() => _sut.GetVehicleImageAsync(request));
    }

    private sealed class InMemoryCatalogRepository : IVehicleCatalogImageRepository
    {
        private readonly Dictionary<string, VehicleCatalogImage> _db = new();

        public Task<VehicleCatalogImage?> GetByNormalizedKeyAsync(string normalizedKey, CancellationToken ct = default)
        {
            _db.TryGetValue(normalizedKey, out var val);
            return Task.FromResult(val);
        }

        public Task AddAsync(VehicleCatalogImage entity, CancellationToken ct = default)
        {
            _db[entity.NormalizedKey] = entity;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeImageProvider : IVehicleImageProvider
    {
        private int _callCount;

        public string ProviderName => "FakeCarsXE";
        public int CallCount => _callCount;
        public VehicleImageProviderResult ConfiguredResult { get; set; } = VehicleImageProviderResult.NotFoundResult();
        public TimeSpan Delay { get; set; } = TimeSpan.Zero;

        public async Task<VehicleImageProviderResult> GetImageAsync(int year, string make, string model, string? trim, string? color, CancellationToken ct = default)
        {
            Interlocked.Increment(ref _callCount);
            if (Delay > TimeSpan.Zero) await Task.Delay(Delay, ct);
            return ConfiguredResult;
        }
    }
}
