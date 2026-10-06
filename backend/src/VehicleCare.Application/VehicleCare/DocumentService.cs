using VehicleCare.Application.Common;
using VehicleCare.Application.Vehicles;
using VehicleCare.Domain.Entities;

namespace VehicleCare.Application.VehicleCare;

public sealed record DocumentDownload(string FileName, string ContentType, Stream Content);

public sealed class DocumentService(IVehicleCareRepository repository, IVehicleRepository vehicles, IDocumentStorage storage, TimeProvider clock)
{
    private static readonly IReadOnlyDictionary<string, string> Allowed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    { ["image/jpeg"] = ".jpg", ["image/png"] = ".png", ["image/heic"] = ".heic", ["application/pdf"] = ".pdf" };
    public const long MaximumSize = 10 * 1024 * 1024;

    public async Task<DocumentDto> UploadAsync(Guid ownerId, Guid vehicleId, Guid maintenanceId, string fileName,
        string contentType, long size, Stream content, CancellationToken ct)
    {
        if (size is <= 0 or > MaximumSize) throw new AppException(400, "document_size_invalid", "El archivo debe pesar entre 1 byte y 10 MB.");
        if (!Allowed.TryGetValue(contentType, out var extension)) throw new AppException(400, "document_type_invalid", "Solo se admiten JPEG, PNG, HEIC o PDF.");
        var safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName) || safeName.Length > 255) throw new AppException(400, "document_name_invalid", "El nombre del archivo no es válido.");
        var key = await storage.SaveAsync(content, extension, ct);
        try
        {
            var document = new Document(vehicleId, maintenanceId, key, safeName, contentType, size, clock.GetUtcNow());
            var saved = await repository.AddDocumentAsync(ownerId, vehicleId, maintenanceId, document, ct);
            return new(saved.Id, saved.FileName, saved.ContentType, saved.Size, saved.CreatedAt);
        }
        catch { await storage.DeleteAsync(key, ct); throw; }
    }

    public async Task<DocumentDownload> DownloadAsync(Guid ownerId, Guid id, CancellationToken ct)
    {
        var document = await repository.GetDocumentAsync(ownerId, id, ct)
            ?? throw new AppException(404, "document_not_found", "No encontramos el documento.");
        return new(document.FileName, document.ContentType, await storage.OpenReadAsync(document.StorageKey, ct));
    }

    public async Task DeleteAsync(Guid ownerId, Guid id, CancellationToken ct)
    {
        var document = await repository.GetDocumentAsync(ownerId, id, ct)
            ?? throw new AppException(404, "document_not_found", "No encontramos el documento.");
        await repository.DeleteDocumentAsync(document, ct);
        await storage.DeleteAsync(document.StorageKey, ct);
    }

    public async Task<VehicleDto> UploadVehiclePhotoAsync(Guid ownerId, Guid vehicleId, string fileName,
        string contentType, long size, Stream content, CancellationToken ct)
    {
        if (size is <= 0 or > MaximumSize) throw new AppException(400, "document_size_invalid", "El archivo debe pesar entre 1 byte y 10 MB.");
        if (!Allowed.TryGetValue(contentType, out var extension)) throw new AppException(400, "document_type_invalid", "Solo se admiten JPEG, PNG, HEIC o PDF.");
        var vehicle = await repository.GetVehicleAsync(ownerId, vehicleId, true, ct)
            ?? throw new AppException(404, "vehicle_not_found", "No encontramos el vehículo.");
        if (vehicle.PhotoKey is not null)
        {
            await storage.DeleteAsync(vehicle.PhotoKey, ct);
        }
        var key = await storage.SaveAsync(content, extension, ct);
        vehicle.SetPhoto(key, clock.GetUtcNow());
        await repository.SaveAsync(ct);
        return (await vehicles.FindAsync(ownerId, vehicleId, ct))!;
    }

    public async Task<DocumentDownload> GetVehiclePhotoAsync(Guid ownerId, Guid vehicleId, CancellationToken ct)
    {
        var vehicle = await repository.GetVehicleAsync(ownerId, vehicleId, false, ct)
            ?? throw new AppException(404, "vehicle_not_found", "No encontramos el vehículo.");
        if (vehicle.PhotoKey is null)
            throw new AppException(404, "photo_not_found", "El vehículo no tiene foto.");
        var ext = Path.GetExtension(vehicle.PhotoKey).ToLowerInvariant();
        var contentType = ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".heic" => "image/heic",
            _ => "application/octet-stream"
        };
        return new($"{vehicle.Plate ?? "vehicle"}-photo{ext}", contentType, await storage.OpenReadAsync(vehicle.PhotoKey, ct));
    }

    public async Task<VehicleDto> DeleteVehiclePhotoAsync(Guid ownerId, Guid vehicleId, CancellationToken ct)
    {
        var vehicle = await repository.GetVehicleAsync(ownerId, vehicleId, true, ct)
            ?? throw new AppException(404, "vehicle_not_found", "No encontramos el vehículo.");
        if (vehicle.PhotoKey is not null)
        {
            await storage.DeleteAsync(vehicle.PhotoKey, ct);
            vehicle.ClearPhoto(clock.GetUtcNow());
            await repository.SaveAsync(ct);
        }
        return (await vehicles.FindAsync(ownerId, vehicleId, ct))!;
    }
}
