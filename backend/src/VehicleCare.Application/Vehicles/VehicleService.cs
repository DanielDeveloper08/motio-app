using FluentValidation;
using VehicleCare.Application.Common;
using VehicleCare.Domain.Entities;

namespace VehicleCare.Application.Vehicles;

public sealed class VehicleService(IVehicleRepository repository, IValidator<CreateVehicleRequest> validator,
    TimeProvider clock)
{
    public Task<IReadOnlyList<VehicleDto>> ListAsync(Guid ownerId, CancellationToken ct) => repository.ListAsync(ownerId, ct);

    public async Task<VehicleDto> GetAsync(Guid ownerId, Guid id, CancellationToken ct) =>
        await repository.FindAsync(ownerId, id, ct)
        ?? throw new AppException(404, "vehicle_not_found", "No encontramos el vehículo.");

    public async Task<VehicleDto> CreateAsync(Guid ownerId, CreateVehicleRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var vehicle = new Vehicle(request.Id, ownerId, request.Type, request.Brand, request.Model,
            request.Year, request.Engine, request.Plate, request.Nickname, request.FuelType,
            request.AcquiredOn, request.InitialMileage, clock.GetUtcNow());
        return await repository.AddAsync(vehicle, ct);
    }
}
