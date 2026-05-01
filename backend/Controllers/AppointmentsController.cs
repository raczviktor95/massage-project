using MassageProject.Api.Data;
using MassageProject.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MassageProject.Api.Controllers;

[Route("api/appointments")]
public sealed class AppointmentsController : MongoCrudController<Appointment>
{
    public AppointmentsController(IMongoRepository<Appointment> repository) : base(repository)
    {
    }

    [HttpPut("{id}")]
    public override async Task<IActionResult> Update(string id, [FromBody] Appointment entity, CancellationToken cancellationToken)
    {
        var appointment = await Repository.GetByIdAsync(id, cancellationToken);
        if (appointment == null)
            return NotFound();

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (appointment.MasseurId != userId)
            return Forbid();

        var updated = await Repository.UpdateAsync(id, entity, cancellationToken);
        return updated ? NoContent() : NotFound();
    }
}
