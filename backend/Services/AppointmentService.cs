using MassageProject.Api.Contracts.Appointments;
using MassageProject.Api.Data;
using MassageProject.Api.Extensions;
using MassageProject.Api.Models;
using MongoDB.Driver;

namespace MassageProject.Api.Services;

public sealed class AppointmentService : IAppointmentService
{
    private readonly IMongoRepository<Appointment> _repository;
    private readonly IMongoCollection<Appointment> _appointments;
    private readonly IMongoCollection<Availability> _availabilities;
    private readonly IMongoCollection<MassageType> _massageTypes;
    private readonly IMongoCollection<Masseur> _masseurs;

    public AppointmentService(IMongoRepository<Appointment> repository, IMongoDatabase database)
    {
        _repository = repository;
        _appointments = database.GetCollection<Appointment>("appointment");
        _availabilities = database.GetCollection<Availability>("availability");
        _massageTypes = database.GetCollection<MassageType>("massagetypes");
        _masseurs = database.GetCollection<Masseur>("masseur");
    }

    public async Task<ServiceResult<List<Appointment>>> ListAsync(string userId, string role, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var filter = role switch
        {
            "admin" => Builders<Appointment>.Filter.Empty,
            "masseur" => Builders<Appointment>.Filter.Eq(x => x.MasseurId, userId),
            _ => Builders<Appointment>.Filter.Eq(x => x.CustomerId, userId)
        };

        var items = await _appointments.Find(filter).ToListAsync(cancellationToken);
        return ServiceResult<List<Appointment>>.Success(items);
    }

    public async Task<ServiceResult<Appointment>> GetByIdAsync(string id, string userId, string role, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var appointment = await _repository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
        {
            return ServiceResult<Appointment>.NotFound();
        }

        return CanAccess(appointment, userId, role)
            ? ServiceResult<Appointment>.Success(appointment)
            : ServiceResult<Appointment>.Forbid();
    }

    public async Task<ServiceResult<Appointment>> CreateAsync(string customerId, CreateAppointmentRequest request, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var massageType = await _massageTypes
            .Find(x => x.Id == request.MassageTypeId && x.Active)
            .FirstOrDefaultAsync(cancellationToken);

        if (massageType is null)
        {
            return ServiceResult<Appointment>.BadRequest("A megadott masszazstipus nem erheto el.");
        }

        var masseur = await _masseurs
            .Find(x => x.UserId == request.MasseurId && x.Active)
            .FirstOrDefaultAsync(cancellationToken);

        if (masseur is null || !(masseur.MassageTypeIds ?? []).Contains(request.MassageTypeId))
        {
            return ServiceResult<Appointment>.BadRequest("A valasztott masszazstipus ehhez a masszorhoz nem erheto el.");
        }

        var startTime = request.StartTime.ToUtc();
        var endTime = startTime.AddMinutes(massageType.DurationMinutes);
        if (startTime <= DateTime.UtcNow)
        {
            return ServiceResult<Appointment>.BadRequest("Csak jovobeli idopont foglalhato.");
        }

        var availability = await _availabilities
            .Find(x => x.MasseurId == request.MasseurId && x.StartTime <= startTime && x.EndTime >= endTime)
            .SortBy(x => x.StartTime)
            .FirstOrDefaultAsync(cancellationToken);

        if (availability is null)
        {
            return ServiceResult<Appointment>.BadRequest("A valasztott idopont nem fer bele egy szabad intervallumba.");
        }

        var hasOverlap = await HasOverlapAsync(request.MasseurId, startTime, endTime, null, cancellationToken);
        if (hasOverlap)
        {
            return ServiceResult<Appointment>.Conflict("Erre az idosavra mar van foglalas.");
        }

        var appointment = new Appointment
        {
            CustomerId = customerId,
            MasseurId = request.MasseurId,
            MassageTypeId = request.MassageTypeId,
            StartTime = startTime,
            EndTime = endTime,
            Status = "pending",
            ExpiresAtUtc = DateTime.UtcNow.AddHours(24)
        };

        var created = await _repository.CreateAsync(appointment, cancellationToken);
        await SplitAvailabilityAsync(availability, startTime, endTime, cancellationToken);

        return ServiceResult<Appointment>.Success(created);
    }

    public async Task<ServiceResult> UpdateAsync(string id, Appointment entity, string userId, string role, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var appointment = await _repository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
        {
            return ServiceResult.NotFound();
        }

        if (!IsAdmin(role) && (!IsMasseur(role) || appointment.MasseurId != userId))
        {
            return ServiceResult.Forbid();
        }

        entity.CustomerId = appointment.CustomerId;
        entity.MasseurId = appointment.MasseurId;
        entity.MassageTypeId = appointment.MassageTypeId;
        entity.StartTime = appointment.StartTime;
        entity.EndTime = appointment.EndTime;
        entity.ExpiresAtUtc = appointment.ExpiresAtUtc;

        var updated = await _repository.UpdateAsync(id, entity, cancellationToken);
        return updated ? ServiceResult.Success() : ServiceResult.NotFound();
    }

    public async Task<ServiceResult> ChangeStatusAsync(string id, string status, string userId, string role, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var appointment = await _repository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
        {
            return ServiceResult.NotFound();
        }

        if (!IsAdmin(role) && appointment.MasseurId != userId)
        {
            return ServiceResult.Forbid();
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

        return updated ? ServiceResult.Success() : ServiceResult.NotFound();
    }

    public async Task<ServiceResult> MoveAsync(string id, MoveAppointmentRequest request, string userId, string role, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var appointment = await _repository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
        {
            return ServiceResult.NotFound();
        }

        if (!IsAdmin(role) && appointment.MasseurId != userId)
        {
            return ServiceResult.Forbid();
        }

        var massageType = await _massageTypes
            .Find(x => x.Id == appointment.MassageTypeId && x.Active)
            .FirstOrDefaultAsync(cancellationToken);

        if (massageType is null)
        {
            return ServiceResult.BadRequest("A foglalashoz tartozo masszazstipus nem erheto el.");
        }

        var startTime = request.StartTime.ToUtc();
        var endTime = startTime.AddMinutes(massageType.DurationMinutes);
        if (startTime <= DateTime.UtcNow)
        {
            return ServiceResult.BadRequest("Csak jovobeli idopontra mozgathato.");
        }

        var hasOverlap = await HasOverlapAsync(appointment.MasseurId, startTime, endTime, appointment.Id, cancellationToken);
        if (hasOverlap)
        {
            return ServiceResult.Conflict("Erre az idosavra mar van foglalas.");
        }

        await ReleaseAvailabilityAsync(appointment, cancellationToken);

        appointment.StartTime = startTime;
        appointment.EndTime = endTime;
        appointment.Status = "pending";
        appointment.ExpiresAtUtc = DateTime.UtcNow.AddHours(24);

        var updated = await _repository.UpdateAsync(id, appointment, cancellationToken);
        return updated ? ServiceResult.Success() : ServiceResult.NotFound();
    }

    public async Task<ServiceResult> DeleteAsync(string id, string userId, string role, CancellationToken cancellationToken)
    {
        var appointment = await _repository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
        {
            return ServiceResult.NotFound();
        }

        if (!CanAccess(appointment, userId, role))
        {
            return ServiceResult.Forbid();
        }

        var deleted = await _repository.DeleteAsync(id, cancellationToken);
        return deleted ? ServiceResult.Success() : ServiceResult.NotFound();
    }

    private async Task<bool> HasOverlapAsync(string masseurId, DateTime startTime, DateTime endTime, string? excludedAppointmentId, CancellationToken cancellationToken)
    {
        return await _appointments.Find(x =>
                x.Id != excludedAppointmentId
                && x.MasseurId == masseurId
                && x.Status != "cancelled"
                && x.StartTime < endTime
                && x.EndTime > startTime)
            .AnyAsync(cancellationToken);
    }

    private static bool CanAccess(Appointment appointment, string userId, string role)
    {
        return IsAdmin(role)
            || appointment.CustomerId == userId
            || (IsMasseur(role) && appointment.MasseurId == userId);
    }

    private static bool IsAdmin(string role) =>
        string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase);

    private static bool IsMasseur(string role) =>
        string.Equals(role, "masseur", StringComparison.OrdinalIgnoreCase);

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
