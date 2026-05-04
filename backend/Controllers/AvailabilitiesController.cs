using MassageProject.Api.Data;
using MassageProject.Api.Extensions;
using MassageProject.Api.Models;
using MassageProject.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MassageProject.Api.Controllers;

[Authorize]
[Route("api/availability")]
public sealed class AvailabilitiesController : MongoCrudController<Availability>
{
    private readonly IAvailabilityService _availabilities;

    public AvailabilitiesController(IMongoRepository<Availability> repository, IAvailabilityService availabilities) : base(repository)
    {
        _availabilities = availabilities;
    }

    [AllowAnonymous]
    [HttpGet]
    public override async Task<ActionResult<IEnumerable<Availability>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await _availabilities.ListFutureAsync(cancellationToken);
        return Ok(items);
    }

    [Authorize(Roles = "masseur")]
    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<Availability>>> GetMine(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var items = await _availabilities.ListFutureForMasseurAsync(userId, cancellationToken);
        return Ok(items);
    }

    [Authorize(Roles = "masseur")]
    [HttpPost]
    public override async Task<ActionResult<Availability>> Create([FromBody] Availability entity, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _availabilities.CreateAsync(userId, entity, cancellationToken);
        return result.Status == ServiceResultStatus.Success && result.Value is not null
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : ToActionResult(result);
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpPut("{id}")]
    public override async Task<IActionResult> Update(string id, [FromBody] Availability entity, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetRole();
        if (userId is null || role is null)
        {
            return Unauthorized();
        }

        var result = await _availabilities.UpdateAsync(id, entity, userId, role, cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpDelete("{id}")]
    public override async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var role = User.GetRole();
        if (userId is null || role is null)
        {
            return Unauthorized();
        }

        var result = await _availabilities.DeleteAsync(id, userId, role, cancellationToken);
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
