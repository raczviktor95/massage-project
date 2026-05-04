using MassageProject.Api.Data;
using MassageProject.Api.Extensions;
using MassageProject.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace MassageProject.Api.Controllers;

[Authorize]
[Route("api/availability")]
public sealed class AvailabilitiesController : MongoCrudController<Availability>
{
    private readonly IMongoCollection<Availability> _availabilities;

    public AvailabilitiesController(IMongoRepository<Availability> repository, IMongoDatabase database) : base(repository)
    {
        _availabilities = database.GetCollection<Availability>("availability");
    }

    [AllowAnonymous]
    [HttpGet]
    public override async Task<ActionResult<IEnumerable<Availability>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await _availabilities
            .Find(x => x.EndTime > DateTime.UtcNow)
            .SortBy(x => x.StartTime)
            .ToListAsync(cancellationToken);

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

        var startTime = entity.StartTime.ToUtc();
        var endTime = entity.EndTime.ToUtc();
        var now = DateTime.UtcNow;

        if (endTime <= startTime)
        {
            return BadRequest(new { message = "A vegidopontnak a kezdo idopont utan kell lennie." });
        }

        if (startTime < now.AddHours(24))
        {
            return BadRequest(new { message = "Uj elerhetoseg legkorabban 24 oraval kesobbre hozhato letre." });
        }

        if (endTime > now.AddMonths(3))
        {
            return BadRequest(new { message = "Uj elerhetoseg legfeljebb 3 honappal kesobbre hozhato letre." });
        }

        var overlaps = await _availabilities.Find(x =>
                x.MasseurId == userId
                && x.StartTime < endTime
                && x.EndTime > startTime)
            .AnyAsync(cancellationToken);

        if (overlaps)
        {
            return Conflict(new { message = "Ez az elerhetoseg atfed egy mar rogzitett intervallummal." });
        }

        var availability = new Availability
        {
            MasseurId = userId,
            StartTime = startTime,
            EndTime = endTime,
            Notes = entity.Notes
        };

        var created = await Repository.CreateAsync(availability, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpPut("{id}")]
    public override async Task<IActionResult> Update(string id, [FromBody] Availability entity, CancellationToken cancellationToken)
    {
        var availability = await Repository.GetByIdAsync(id, cancellationToken);
        if (availability is null)
        {
            return NotFound();
        }

        var userId = User.GetUserId();
        if (!User.IsAdmin() && availability.MasseurId != userId)
        {
            return Forbid();
        }

        entity.MasseurId = availability.MasseurId;
        var updated = await Repository.UpdateAsync(id, entity, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpDelete("{id}")]
    public override async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var availability = await Repository.GetByIdAsync(id, cancellationToken);
        if (availability is null)
        {
            return NotFound();
        }

        var userId = User.GetUserId();
        if (!User.IsAdmin() && availability.MasseurId != userId)
        {
            return Forbid();
        }

        return await base.Delete(id, cancellationToken);
    }
}
