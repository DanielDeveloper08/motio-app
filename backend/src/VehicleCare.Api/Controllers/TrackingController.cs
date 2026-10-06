using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VehicleCare.Application.VehicleCare;

namespace VehicleCare.Api.Controllers;

[ApiController, Authorize]
public sealed class TrackingController(VehicleCareService care) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst("sub")!.Value);

    [HttpGet("api/maintenance-types"), AllowAnonymous]
    public Task<IReadOnlyList<MaintenanceTypeDto>> Types(CancellationToken ct) => care.ListTypesAsync(ct);

    [HttpGet("api/schedule")]
    public Task<IReadOnlyList<ScheduleDto>> Schedule(CancellationToken ct) => care.ListSchedulesAsync(UserId, null, ct);

    [HttpGet("api/expenses/summary")]
    public Task<ExpenseSummaryDto> ExpenseSummary([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct) =>
        care.ExpenseSummaryAsync(UserId, null, from, to, ct);

    [HttpGet("api/expenses")]
    public Task<IReadOnlyList<ExpenseItemDto>> Expenses([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct) =>
        care.ListExpensesAsync(UserId, from, to, ct);
}
