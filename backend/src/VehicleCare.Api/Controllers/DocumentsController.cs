using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VehicleCare.Application.VehicleCare;

namespace VehicleCare.Api.Controllers;

[ApiController, Authorize, Route("api")]
public sealed class DocumentsController(DocumentService documents) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst("sub")!.Value);

    [HttpPost("vehicles/{vehicleId:guid}/maintenance/{maintenanceId:guid}/documents")]
    [RequestSizeLimit(DocumentService.MaximumSize)]
    public async Task<ActionResult<DocumentDto>> Upload(Guid vehicleId, Guid maintenanceId, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        var value = await documents.UploadAsync(UserId, vehicleId, maintenanceId, file.FileName, file.ContentType, file.Length, stream, ct);
        return CreatedAtAction(nameof(Download), new { id = value.Id }, value);
    }

    [HttpGet("documents/{id:guid}")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var value = await documents.DownloadAsync(UserId, id, ct);
        return File(value.Content, value.ContentType, value.FileName);
    }

    [HttpDelete("documents/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) { await documents.DeleteAsync(UserId, id, ct); return NoContent(); }
}
