using System.Collections.Concurrent;
using FluentValidation;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using VehicleCare.Domain.Entities;

namespace VehicleCare.Application.Catalog;

public sealed class VehicleImageService
{
    private static readonly ConcurrentDictionary<string, Task<VehicleImageResponseDto>> InFlightRequests = new();

    private static readonly TimeSpan NegativeCacheNotFoundTtl = TimeSpan.FromDays(7);
    private static readonly TimeSpan NegativeCacheRateLimitedTtl = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan NegativeCacheFailureTtl = TimeSpan.FromMinutes(5);

    private readonly IVehicleCatalogImageRepository _repository;
    private readonly IVehicleImageProvider _provider;
    private readonly IMemoryCache _memoryCache;
    private readonly IValidator<VehicleImageRequest> _validator;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<VehicleImageService> _logger;

    public VehicleImageService(
        IVehicleCatalogImageRepository repository,
        IVehicleImageProvider provider,
        IMemoryCache memoryCache,
        IValidator<VehicleImageRequest> validator,
        TimeProvider timeProvider,
        ILogger<VehicleImageService> logger)
    {
        _repository = repository;
        _provider = provider;
        _memoryCache = memoryCache;
        _validator = validator;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<VehicleImageResponseDto> GetVehicleImageAsync(VehicleImageRequest request, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAsync(request, ct);

        var normalizedKey = VehicleCatalogImage.BuildNormalizedKey(request.Year, request.Make, request.Model, request.Trim, request.Color);

        // 1. Paso 1: Buscar en Base de Datos PostgreSQL
        var existing = await _repository.GetByNormalizedKeyAsync(normalizedKey, ct);
        if (existing is not null)
        {
            _logger.LogInformation("VehicleImage.DatabaseHit for key {NormalizedKey}", normalizedKey);
            return new VehicleImageResponseDto(
                existing.Year,
                existing.Make,
                existing.Model,
                existing.Trim,
                existing.Color,
                existing.ImageUrl,
                HasImage: true);
        }

        // 2. Paso 2: Buscar en Negative Cache (evitar reintentos hacia CarsXE si recientemente falló o no existe)
        var negativeCacheKey = $"negative-catalog-img:{normalizedKey}";
        if (_memoryCache.TryGetValue(negativeCacheKey, out string? reason))
        {
            _logger.LogInformation("VehicleImage.CacheHit (Negative) for key {NormalizedKey}, Reason: {Reason}", normalizedKey, reason);
            return new VehicleImageResponseDto(
                request.Year,
                request.Make,
                request.Model,
                request.Trim,
                request.Color,
                ImageUrl: null,
                HasImage: false);
        }

        _logger.LogInformation("VehicleImage.CacheMiss for key {NormalizedKey}. Coordinating external provider resolution.", normalizedKey);

        // 3. Paso 3: Single-Flight deduplication para llamadas concurrentes con la misma clave
        return await InFlightRequests.GetOrAdd(
            normalizedKey,
            _ => ResolveFromProviderAndPersistAsync(normalizedKey, request, negativeCacheKey, CancellationToken.None))
            .WaitAsync(ct);
    }

    private async Task<VehicleImageResponseDto> ResolveFromProviderAndPersistAsync(
        string normalizedKey,
        VehicleImageRequest request,
        string negativeCacheKey,
        CancellationToken ct)
    {
        try
        {
            // Doble comprobación en BD por si otra tarea concurrente acaba de persistirla
            var doubleCheck = await _repository.GetByNormalizedKeyAsync(normalizedKey, ct);
            if (doubleCheck is not null)
            {
                _logger.LogInformation("VehicleImage.DatabaseHit (Post-Lock) for key {NormalizedKey}", normalizedKey);
                return new VehicleImageResponseDto(
                    doubleCheck.Year,
                    doubleCheck.Make,
                    doubleCheck.Model,
                    doubleCheck.Trim,
                    doubleCheck.Color,
                    doubleCheck.ImageUrl,
                    HasImage: true);
            }

            _logger.LogInformation("VehicleImage.ProviderRequest for key {NormalizedKey} using provider {Provider}", normalizedKey, _provider.ProviderName);

            var result = await _provider.GetImageAsync(request.Year, request.Make, request.Model, request.Trim, request.Color, ct);

            switch (result.Status)
            {
                case VehicleImageProviderStatus.Success when !string.IsNullOrWhiteSpace(result.ImageUrl):
                    var now = _timeProvider.GetUtcNow();
                    var entity = new VehicleCatalogImage(
                        Guid.NewGuid(),
                        request.Make,
                        request.Model,
                        request.Year,
                        request.Trim,
                        request.Color,
                        result.ImageUrl,
                        _provider.ProviderName,
                        result.ProviderReference,
                        now);

                    await _repository.AddAsync(entity, ct);
                    await _repository.SaveChangesAsync(ct);

                    _logger.LogInformation("VehicleImage.ProviderSuccess for key {NormalizedKey}. Image persisted.", normalizedKey);

                    return new VehicleImageResponseDto(
                        entity.Year,
                        entity.Make,
                        entity.Model,
                        entity.Trim,
                        entity.Color,
                        entity.ImageUrl,
                        HasImage: true);

                case VehicleImageProviderStatus.NotFound:
                    _logger.LogInformation("VehicleImage.ProviderNotFound for key {NormalizedKey}. Caching negative result for {TtlDays} days.", normalizedKey, NegativeCacheNotFoundTtl.TotalDays);
                    _memoryCache.Set(negativeCacheKey, "NotFound", NegativeCacheNotFoundTtl);
                    break;

                case VehicleImageProviderStatus.RateLimited:
                    _logger.LogWarning("VehicleImage.ProviderRateLimited for key {NormalizedKey}. Caching negative result for {TtlMinutes} minutes.", normalizedKey, NegativeCacheRateLimitedTtl.TotalMinutes);
                    _memoryCache.Set(negativeCacheKey, "RateLimited", NegativeCacheRateLimitedTtl);
                    break;

                case VehicleImageProviderStatus.Disabled:
                    _logger.LogInformation("VehicleImage.ProviderDisabled for key {NormalizedKey}.", normalizedKey);
                    break;

                case VehicleImageProviderStatus.Failure:
                default:
                    _logger.LogWarning("VehicleImage.ProviderFailure for key {NormalizedKey}. Error: {Error}. Caching negative result for {TtlMinutes} minutes.", normalizedKey, result.ErrorMessage, NegativeCacheFailureTtl.TotalMinutes);
                    _memoryCache.Set(negativeCacheKey, "Failure", NegativeCacheFailureTtl);
                    break;
            }

            return new VehicleImageResponseDto(
                request.Year,
                request.Make,
                request.Model,
                request.Trim,
                request.Color,
                ImageUrl: null,
                HasImage: false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error resolving image for key {NormalizedKey}. Applying transient negative cache.", normalizedKey);
            _memoryCache.Set(negativeCacheKey, "Exception", NegativeCacheFailureTtl);
            return new VehicleImageResponseDto(
                request.Year,
                request.Make,
                request.Model,
                request.Trim,
                request.Color,
                ImageUrl: null,
                HasImage: false);
        }
        finally
        {
            InFlightRequests.TryRemove(normalizedKey, out _);
        }
    }
}
