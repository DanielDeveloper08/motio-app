using Microsoft.EntityFrameworkCore;
using VehicleCare.Application.Catalog;
using VehicleCare.Domain.Entities;

namespace VehicleCare.Infrastructure.Persistence;

public sealed class VehicleCatalogImageRepository(AppDbContext db) : IVehicleCatalogImageRepository
{
    public Task<VehicleCatalogImage?> GetByNormalizedKeyAsync(string normalizedKey, CancellationToken ct = default) =>
        db.VehicleCatalogImages.AsNoTracking().FirstOrDefaultAsync(x => x.NormalizedKey == normalizedKey, ct);

    public async Task AddAsync(VehicleCatalogImage entity, CancellationToken ct = default) =>
        await db.VehicleCatalogImages.AddAsync(entity, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);
}
