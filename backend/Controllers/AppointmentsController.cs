using MassageProject.Api.Contracts.Appointments;
using MassageProject.Api.Data;
using MassageProject.Api.Extensions;
using MassageProject.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace MassageProject.Api.Controllers;

[Authorize]
[Route("api/appointments")]
public sealed class AppointmentsController : MongoCrudController<Appointment>
{
    private readonly IMongoCollection<Appointment> _appointments;
    private readonly IMongoCollection<Availability> _availabilities;
    private readonly IMongoCollection<MassageType> _massageTypes;

    public AppointmentsController(IMongoRepository<Appointment> repository, IMongoDatabase database) : base(repository)
    {
        _appointments = database.GetCollection<Appointment>("appointment");
        _availabilities = database.GetCollection<Availability>("availability");
        _massageTypes = database.GetCollection<MassageType>("massagetypes");
    }

    [HttpGet]
    public override async Task<ActionResult<IEnumerable<Appointment>>> GetAll(CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var filter = User.GetRole() switch
        {
            "admin" => Builders<Appointment>.Filter.Empty,
            "masseur" => Builders<Appointment>.Filter.Eq(x => x.MasseurId, userId),
            _ => Builders<Appointment>.Filter.Eq(x => x.CustomerId, userId)
        };

        var items = await _appointments.Find(filter).ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id}")]
    public override async Task<ActionResult<Appointment>> GetById(string id, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var appointment = await Repository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
        {
            return NotFound();
        }

        return CanAccess(appointment) ? Ok(appointment) : Forbid();
    }

    [NonAction]
    public override Task<ActionResult<Appointment>> Create([FromBody] Appointment entity, CancellationToken cancellationToken) =>
        base.Create(entity, cancellationToken);

    [Authorize(Roles = "customer")]
    [HttpPost]
    public async Task<ActionResult<Appointment>> CreateAppointment([FromBody] CreateAppointmentRequest request, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var massageType = await _massageTypes
            .Find(x => x.Id == request.MassageTypeId && x.Active)
            .FirstOrDefaultAsync(cancellationToken);

        if (massageType is null)
        {
            return BadRequest(new { message = "A megadott masszázstipus nem érhető el." });
        }

        var startTime = request.StartTime.ToUtc();
        var endTime = startTime.AddMinutes(massageType.DurationMinutes);
        if (startTime <= DateTime.UtcNow)
        {
            return BadRequest(new { message = "Csak jövőbeli időpont foglalható." });
        }

        var availability = await _availabilities
            .Find(x => x.MasseurId == request.MasseurId && x.StartTime <= startTime && x.EndTime >= endTime)
            .SortBy(x => x.StartTime)
            .FirstOrDefaultAsync(cancellationToken);

        if (availability is null)
        {
            return BadRequest(new { message = "A választott időpont nem fér bele egy szabad intervallumba." });
        }

        var hasOverlap = await _appointments.Find(x =>
                x.MasseurId == request.MasseurId
                && x.Status != "cancelled"
                && x.StartTime < endTime
                && x.EndTime > startTime)
            .AnyAsync(cancellationToken);

        if (hasOverlap)
        {
            return Conflict(new { message = "Erre az idősávra már van foglalás." });
        }

        var appointment = new Appointment
        {
            CustomerId = userId,
            MasseurId = request.MasseurId,
            MassageTypeId = request.MassageTypeId,
            StartTime = startTime,
            EndTime = endTime,
            Status = "pending",
            ExpiresAtUtc = DateTime.UtcNow.AddHours(24)
        };

        var created = await Repository.CreateAsync(appointment, cancellationToken);
        await SplitAvailabilityAsync(availability, startTime, endTime, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id}")]
    public override async Task<IActionResult> Update(string id, [FromBody] Appointment entity, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var appointment = await Repository.GetByIdAsync(id, cancellationToken);
        if (appointment == null)
            return NotFound();

        var userId = User.GetUserId();
        if (!User.IsAdmin() && (!User.IsMasseur() || appointment.MasseurId != userId))
            return Forbid();

        entity.CustomerId = appointment.CustomerId;
        entity.MasseurId = appointment.MasseurId;
        entity.MassageTypeId = appointment.MassageTypeId;
        entity.StartTime = appointment.StartTime;
        entity.EndTime = appointment.EndTime;
        entity.ExpiresAtUtc = appointment.ExpiresAtUtc;
        var updated = await Repository.UpdateAsync(id, entity, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpPost("{id}/confirm")]
    public async Task<IActionResult> Confirm(string id, CancellationToken cancellationToken)
    {
        return await ChangeMasseurAppointmentStatusAsync(id, "confirmed", cancellationToken);
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpPost("{id}/reject")]
    public async Task<IActionResult> Reject(string id, CancellationToken cancellationToken)
    {
        return await ChangeMasseurAppointmentStatusAsync(id, "cancelled", cancellationToken);
    }

    [Authorize(Roles = "masseur,admin")]
    [HttpPost("{id}/move")]
    public async Task<IActionResult> Move(string id, [FromBody] MoveAppointmentRequest request, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var appointment = await Repository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
        {
            return NotFound();
        }

        var userId = User.GetUserId();
        if (!User.IsAdmin() && appointment.MasseurId != userId)
        {
            return Forbid();
        }

        var massageType = await _massageTypes
            .Find(x => x.Id == appointment.MassageTypeId && x.Active)
            .FirstOrDefaultAsync(cancellationToken);

        if (massageType is null)
        {
            return BadRequest(new { message = "A foglalashoz tartozo masszazstipus nem erheto el." });
        }

        var startTime = request.StartTime.ToUtc();
        var endTime = startTime.AddMinutes(massageType.DurationMinutes);
        if (startTime <= DateTime.UtcNow)
        {
            return BadRequest(new { message = "Csak jovobeli idopontra mozgathato." });
        }

        var availability = await _availabilities
            .Find(x => x.MasseurId == appointment.MasseurId && x.StartTime <= startTime && x.EndTime >= endTime)
            .SortBy(x => x.StartTime)
            .FirstOrDefaultAsync(cancellationToken);

        if (availability is null)
        {
            return BadRequest(new { message = "Az uj idopont nem fer bele egy szabad intervallumba." });
        }

        var hasOverlap = await _appointments.Find(x =>
                x.Id != appointment.Id
                && x.MasseurId == appointment.MasseurId
                && x.Status != "cancelled"
                && x.StartTime < endTime
                && x.EndTime > startTime)
            .AnyAsync(cancellationToken);

        if (hasOverlap)
        {
            return Conflict(new { message = "Erre az idosavra mar van foglalas." });
        }

        await ReleaseAvailabilityAsync(appointment, cancellationToken);

        appointment.StartTime = startTime;
        appointment.EndTime = endTime;
        appointment.Status = "pending";
        appointment.ExpiresAtUtc = DateTime.UtcNow.AddHours(24);

        var updated = await Repository.UpdateAsync(id, appointment, cancellationToken);
        if (!updated)
        {
            return NotFound();
        }

        await SplitAvailabilityAsync(availability, startTime, endTime, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public override async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var appointment = await Repository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!CanAccess(appointment))
        {
            return Forbid();
        }

        return await base.Delete(id, cancellationToken);
    }

    private bool CanAccess(Appointment appointment)
    {
        var userId = User.GetUserId();

        return User.IsAdmin()
            || appointment.CustomerId == userId
            || (User.IsMasseur() && appointment.MasseurId == userId);
    }


    private async Task<IActionResult> ChangeMasseurAppointmentStatusAsync(string id, string status, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var appointment = await Repository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
        {
            return NotFound();
        }

        var userId = User.GetUserId();
        if (!User.IsAdmin() && appointment.MasseurId != userId)
        {
            return Forbid();
        }

        var update = status == "pending"
            ? Builders<Appointment>.Update
                .Set(x => x.Status, status)
                .Set(x => x.ExpiresAtUtc, DateTime.UtcNow.AddHours(24))
                .Set(x => x.UpdatedAt, DateTime.UtcNow)
            : Builders<Appointment>.Update
                .Set(x => x.Status, status)
                .Unset(x => x.ExpiresAtUtc)
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

        var updateResult = await _appointments.UpdateOneAsync(x => x.Id == id, update, cancellationToken: cancellationToken);
        var updated = updateResult.ModifiedCount > 0;
        if (status == "cancelled" && updated)
        {
            await ReleaseAvailabilityAsync(appointment, cancellationToken);
        }

        return updated ? NoContent() : NotFound();
    }

    private async Task ExpirePendingAppointmentsAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var expired = await _appointments
            .Find(x => x.Status == "pending" && x.ExpiresAtUtc != null && x.ExpiresAtUtc <= now)
            .ToListAsync(cancellationToken);

        if (expired.Count == 0)
        {
            return;
        }

        var releasedAvailabilities = expired.Select(appointment => new Availability
        {
            MasseurId = appointment.MasseurId,
            StartTime = appointment.StartTime,
            EndTime = appointment.EndTime,
            Notes = "Lejart foglalasi idosav",
            CreatedAt = now,
            UpdatedAt = now
        }).ToList();

        await _availabilities.InsertManyAsync(releasedAvailabilities, cancellationToken: cancellationToken);

        var expiredIds = expired.Select(appointment => appointment.Id).ToList();
        var update = Builders<Appointment>.Update
            .Set(x => x.Status, "cancelled")
            .Set(x => x.UpdatedAt, now);

        await _appointments.UpdateManyAsync(
            Builders<Appointment>.Filter.In(x => x.Id, expiredIds),
            update,
            cancellationToken: cancellationToken);
    }

    private async Task ReleaseAvailabilityAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        await _availabilities.InsertOneAsync(new Availability
        {
            MasseurId = appointment.MasseurId,
            StartTime = appointment.StartTime,
            EndTime = appointment.EndTime,
            Notes = "Felszabadult foglalasi idosav",
            CreatedAt = now,
            UpdatedAt = now
        }, cancellationToken: cancellationToken);
    }

    private async Task SplitAvailabilityAsync(Availability availability, DateTime bookedStart, DateTime bookedEnd, CancellationToken cancellationToken)
    {
        await _availabilities.DeleteOneAsync(x => x.Id == availability.Id, cancellationToken);

        var now = DateTime.UtcNow;
        var remainder = new List<Availability>();
        if (availability.StartTime < bookedStart)
        {
            remainder.Add(new Availability
            {
                MasseurId = availability.MasseurId,
                StartTime = availability.StartTime,
                EndTime = bookedStart,
                Notes = availability.Notes,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        if (bookedEnd < availability.EndTime)
        {
            remainder.Add(new Availability
            {
                MasseurId = availability.MasseurId,
                StartTime = bookedEnd,
                EndTime = availability.EndTime,
                Notes = availability.Notes,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        if (remainder.Count > 0)
        {
            await _availabilities.InsertManyAsync(remainder, cancellationToken: cancellationToken);
        }
    }
}
