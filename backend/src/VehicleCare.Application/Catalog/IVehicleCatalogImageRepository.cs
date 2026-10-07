using VehicleCare.Domain.Entities;

namespace VehicleCare.Application.Catalog;

public interface IVehicleCatalogImageRepository
{
    Task<VehicleCatalogImage?> GetByNormalizedKeyAsync(string normalizedKey, CancellationToken ct = default);
    Task AddAsync(VehicleCatalogImage entity, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
