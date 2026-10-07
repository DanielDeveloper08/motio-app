using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VehicleCare.Application.Catalog;

namespace VehicleCare.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/catalog/vehicles")]
public sealed class CatalogController(VehicleImageService imageService) : ControllerBase
{
    [HttpGet("image")]
    [EnableRateLimiting("catalog-images")]
    [ProducesResponseType(typeof(VehicleImageResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<VehicleImageResponseDto>> GetImage(
        [FromQuery] int year,
        [FromQuery] string make,
        [FromQuery] string model,
        [FromQuery] string? trim,
        [FromQuery] string? color,
        CancellationToken ct)
    {
        var request = new VehicleImageRequest(year, make, model, trim, color);
        var result = await imageService.GetVehicleImageAsync(request, ct);
        return Ok(result);
    }
}
