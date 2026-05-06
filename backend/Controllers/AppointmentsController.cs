using MassageProject.Api.Contracts.Appointments;
using MassageProject.Api.Data;
using MassageProject.Api.Extensions;
using MassageProject.Api.Models;
using MassageProject.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MassageProject.Api.Controllers;

[Authorize]
[Route("api/appointments")]
public sealed class AppointmentsController : MongoCrudController<Appointment>
{
    private readonly IAppointmentService _appointments;

    public AppointmentsController(IMongoRepository<Appointment> repository, IAppointmentService appointments) : base(repository)
    {
        _appointments = appointments;
    }

    [HttpGet]
    public override async Task<ActionResult<IEnumerable<Appointment>>> GetAll(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetRole();
        if (userId is null || role is null)
        {
            return Unauthorized();
        }

        var result = await _appointments.ListAsync(userId, role, cancellationToken);
        return result.Status switch
        {
            ServiceResultStatus.Success => Ok(result.Value ?? []),
            ServiceResultStatus.BadRequest => BadRequest(Message(result.Message)),
            ServiceResultStatus.Conflict => Conflict(Message(result.Message)),
            ServiceResultStatus.Forbid => Forbid(),
            _ => NotFound(Message(result.Message))
        };
    }

    [HttpGet("{id}")]
    public override async Task<ActionResult<Appointment>> GetById(string id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetRole();
        if (userId is null || role is null)
        {
            return Unauthorized();
        }

        var result = await _appointments.GetByIdAsync(id, userId, role, cancellationToken);
        return ToActionResult(result);
    }

    [NonAction]
    public override Task<ActionResult<Appointment>> Create([FromBody] Appointment entity, CancellationToken cancellationToken) =>
        base.Create(entity, cancellationToken);

    [Authorize(Roles = "customer")]
    [HttpPost]
    public async Task<ActionResult<Appointment>> CreateAppointment([FromBody] CreateAppointmentRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _appointments.CreateAsync(userId, request, cancellationToken);
        return result.Status == ServiceResultStatus.Success && result.Value is not null
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : ToActionResult(result);
    }

    [Authorize(Roles = "masseur")]
    [HttpPost("manual")]
    public async Task<ActionResult<Appointment>> CreateManualAppointment([FromBody] CreateManualAppointmentRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _appointments.CreateByMasseurAsync(userId, request, cancellationToken);
        return result.Status == ServiceResultStatus.Success && result.Value is not null
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : ToActionResult(result);
    }

    [HttpPut("{id}")]
    public override async Task<IActionResult> Update(string id, [FromBody] Appointment entity, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetRole();
        if (userId is null || role is null)
        {
            return Unauthorized();
        }

        var result = await _appointments.UpdateAsync(id, entity, userId, role, cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpPost("{id}/confirm")]
    public async Task<IActionResult> Confirm(string id, CancellationToken cancellationToken)
    {
        return await ChangeStatusAsync(id, "confirmed", cancellationToken);
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpPost("{id}/reject")]
    public async Task<IActionResult> Reject(string id, CancellationToken cancellationToken)
    {
        return await ChangeStatusAsync(id, "cancelled", cancellationToken);
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpPost("{id}/complete")]
    public async Task<IActionResult> Complete(string id, CancellationToken cancellationToken)
    {
        return await ChangeStatusAsync(id, "completed", cancellationToken);
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpPost("{id}/no-show")]
    public async Task<IActionResult> NoShow(string id, CancellationToken cancellationToken)
    {
        return await ChangeStatusAsync(id, "no_show", cancellationToken);
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpPost("{id}/move")]
    public async Task<IActionResult> Move(string id, [FromBody] MoveAppointmentRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetRole();
        if (userId is null || role is null)
        {
            return Unauthorized();
        }

        var result = await _appointments.MoveAsync(id, request, userId, role, cancellationToken);
        return ToActionResult(result);
    }

    [HttpDelete("{id}")]
    public override async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetRole();
        if (userId is null || role is null)
        {
            return Unauthorized();
        }

        var result = await _appointments.DeleteAsync(id, userId, role, cancellationToken);
        return ToActionResult(result);
    }

    private async Task<IActionResult> ChangeStatusAsync(string id, string status, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetRole();
        if (userId is null || role is null)
        {
            return Unauthorized();
        }

        var result = await _appointments.ChangeStatusAsync(id, status, userId, role, cancellationToken);
        return ToActionResult(result);
    }

    private ActionResult<T> ToActionResult<T>(ServiceResult<T> result)
    {
        return result.Status switch
        {
            ServiceResultStatus.Success => result.Value is null ? NotFound() : Ok(result.Value),
            ServiceResultStatus.BadRequest => BadRequest(Message(result.Message)),
            ServiceResultStatus.Conflict => Conflict(Message(result.Message)),
            ServiceResultStatus.Forbid => Forbid(),
            _ => NotFound(Message(result.Message))
        };
    }

    private IActionResult ToActionResult(ServiceResult result)
    {
        return result.Status switch
        {
            ServiceResultStatus.Success => NoContent(),
            ServiceResultStatus.BadRequest => BadRequest(Message(result.Message)),
            ServiceResultStatus.Conflict => Conflict(Message(result.Message)),
            ServiceResultStatus.Forbid => Forbid(),
            _ => NotFound(Message(result.Message))
        };
    }

    private static object Message(string? message) => new { message };
}
