using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VehicleCare.Application.Vehicles;
using VehicleCare.Application.VehicleCare;

namespace VehicleCare.Api.Controllers;

[ApiController, Authorize, Route("api/vehicles")]
public sealed class VehiclesController(VehicleService vehicles, VehicleCareService care, DocumentService documents) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst("sub")!.Value);

    [HttpGet]
    public Task<IReadOnlyList<VehicleDto>> List(CancellationToken ct) => vehicles.ListAsync(UserId, ct);

    [HttpGet("{id:guid}")]
    public Task<VehicleDto> Get(Guid id, CancellationToken ct) => vehicles.GetAsync(UserId, id, ct);

    [HttpPost]
    public async Task<ActionResult<VehicleDto>> Create(CreateVehicleRequest request, CancellationToken ct)
    {
        var vehicle = await vehicles.CreateAsync(UserId, request, ct);
        return CreatedAtAction(nameof(Get), new { id = vehicle.Id }, vehicle);
    }

    [HttpPut("{id:guid}")]
    public Task<VehicleDto> Update(Guid id, UpdateVehicleRequest request, CancellationToken ct) => care.UpdateVehicleAsync(UserId, id, request, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) { await care.DeleteVehicleAsync(UserId, id, ct); return NoContent(); }

    [HttpGet("{id:guid}/dashboard")]
    public Task<VehicleDashboardDto> Dashboard(Guid id, CancellationToken ct) => care.DashboardAsync(UserId, id, ct);

    [HttpGet("{id:guid}/mileage")]
    public Task<IReadOnlyList<MileageHistoryDto>> Mileage(Guid id, CancellationToken ct) => care.ListMileageAsync(UserId, id, ct);

    [HttpPost("{id:guid}/mileage")]
    public async Task<ActionResult<MileageHistoryDto>> AddMileage(Guid id, AddMileageRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await care.AddMileageAsync(UserId, id, request, ct));

    [HttpGet("{id:guid}/maintenance")]
    public Task<IReadOnlyList<MaintenanceRecordDto>> Maintenance(Guid id, CancellationToken ct) => care.ListMaintenanceAsync(UserId, id, ct);

    [HttpPost("{id:guid}/maintenance")]
    public async Task<ActionResult<MaintenanceRecordDto>> AddMaintenance(Guid id, CreateMaintenanceRequest request, CancellationToken ct)
    {
        var value = await care.AddMaintenanceAsync(UserId, id, request, ct);
        return CreatedAtAction(nameof(MaintenanceDetail), new { id, maintenanceId = value.Id }, value);
    }

    [HttpGet("{id:guid}/maintenance/{maintenanceId:guid}")]
    public Task<MaintenanceRecordDto> MaintenanceDetail(Guid id, Guid maintenanceId, CancellationToken ct) =>
        care.GetMaintenanceAsync(UserId, id, maintenanceId, ct);

    [HttpGet("{id:guid}/schedule")]
    public Task<IReadOnlyList<ScheduleDto>> Schedule(Guid id, CancellationToken ct) => care.ListSchedulesAsync(UserId, id, ct);

    [HttpPut("{id:guid}/schedule/{maintenanceTypeId:guid}")]
    public Task<ScheduleDto> ConfigureSchedule(Guid id, Guid maintenanceTypeId, ConfigureScheduleRequest request, CancellationToken ct) =>
        care.ConfigureScheduleAsync(UserId, id, maintenanceTypeId, request, ct);

    [HttpPost("{id:guid}/photo")]
    [RequestSizeLimit(DocumentService.MaximumSize)]
    public async Task<ActionResult<VehicleDto>> UploadPhoto(Guid id, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        var vehicle = await documents.UploadVehiclePhotoAsync(UserId, id, file.FileName, file.ContentType, file.Length, stream, ct);
        return Ok(vehicle);
    }

    [HttpGet("{id:guid}/photo")]
    public async Task<IActionResult> GetPhoto(Guid id, CancellationToken ct)
    {
        var value = await documents.GetVehiclePhotoAsync(UserId, id, ct);
        return File(value.Content, value.ContentType, value.FileName);
    }

    [HttpDelete("{id:guid}/photo")]
    public async Task<ActionResult<VehicleDto>> DeletePhoto(Guid id, CancellationToken ct) =>
        Ok(await documents.DeleteVehiclePhotoAsync(UserId, id, ct));
}
