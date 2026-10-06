using VehicleCare.Application.Common;
using VehicleCare.Application.VehicleCare;

namespace VehicleCare.Infrastructure.Storage;

public sealed class DocumentStorageOptions { public string Root { get; set; } = ""; }

public sealed class LocalDocumentStorage(Microsoft.Extensions.Options.IOptions<DocumentStorageOptions> options) : IDocumentStorage
{
    private readonly string root = Prepare(options.Value.Root);

    public async Task<string> SaveAsync(Stream source, string extension, CancellationToken ct)
    {
        var key = $"{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid():N}{extension}";
        var path = Resolve(key); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var destination = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        await source.CopyToAsync(destination, ct); return key;
    }

    public Task<Stream> OpenReadAsync(string key, CancellationToken ct)
    {
        var path = Resolve(key);
        if (!File.Exists(path)) throw new AppException(404, "document_content_missing", "El archivo ya no está disponible.");
        return Task.FromResult<Stream>(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true));
    }

    public Task DeleteAsync(string key, CancellationToken ct) { var path = Resolve(key); if (File.Exists(path)) File.Delete(path); return Task.CompletedTask; }
    private static string Prepare(string configured)
    {
        var value = string.IsNullOrWhiteSpace(configured) ? Path.Combine(AppContext.BaseDirectory, "documents") : configured;
        var full = Path.GetFullPath(value); Directory.CreateDirectory(full); return full;
    }
    private string Resolve(string key)
    {
        var value = Path.GetFullPath(Path.Combine(root, key.Replace('/', Path.DirectorySeparatorChar)));
        if (!value.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal)) throw new AppException(400, "document_key_invalid", "Ruta inválida.");
        return value;
    }
}
