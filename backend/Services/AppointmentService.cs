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
    private readonly IMongoCollection<User> _users;
    private readonly IMongoCollection<Customer> _customers;

    public AppointmentService(IMongoRepository<Appointment> repository, IMongoDatabase database)
    {
        _repository = repository;
        _appointments = database.GetCollection<Appointment>("appointment");
        _availabilities = database.GetCollection<Availability>("availability");
        _massageTypes = database.GetCollection<MassageType>("massagetypes");
        _masseurs = database.GetCollection<Masseur>("masseur");
        _users = database.GetCollection<User>("users");
        _customers = database.GetCollection<Customer>("customers");
    }

    public async Task<ServiceResult<List<AppointmentListItem>>> ListAsync(string userId, string role, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var filter = role switch
        {
            "admin" => Builders<Appointment>.Filter.Empty,
            "masseur" => Builders<Appointment>.Filter.Eq(x => x.MasseurId, userId),
            _ => Builders<Appointment>.Filter.Eq(x => x.CustomerId, userId)
        };
        filter &= Builders<Appointment>.Filter.Gte(x => x.StartTime, TodayStartUtc());

        var items = await _appointments.Find(filter).ToListAsync(cancellationToken);
        var enrichedItems = await EnrichAppointmentsWithCustomerDetailsAsync(items, cancellationToken);
        return ServiceResult<List<AppointmentListItem>>.Success(enrichedItems);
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

    public async Task<ServiceResult<Appointment>> CreateByMasseurAsync(string masseurId, CreateManualAppointmentRequest request, CancellationToken cancellationToken)
    {
        await ExpirePendingAppointmentsAsync(cancellationToken);

        var masseur = await _masseurs
            .Find(x => x.UserId == masseurId && x.Active)
            .FirstOrDefaultAsync(cancellationToken);

        if (masseur is null)
        {
            return ServiceResult<Appointment>.BadRequest("A masszor profil nem erheto el.");
        }

        var massageType = await _massageTypes
            .Find(x => x.Id == request.MassageTypeId && x.Active)
            .FirstOrDefaultAsync(cancellationToken);

        if (massageType is null || !(masseur.MassageTypeIds ?? []).Contains(request.MassageTypeId))
        {
            return ServiceResult<Appointment>.BadRequest("A valasztott masszazstipus ehhez a masszorhoz nem erheto el.");
        }

        var startTime = request.StartTime.ToUtc();
        var endTime = startTime.AddMinutes(massageType.DurationMinutes);
        if (startTime <= DateTime.UtcNow)
        {
            return ServiceResult<Appointment>.BadRequest("Csak jovobeli idopont veheto fel.");
        }

        var hasOverlap = await HasOverlapAsync(masseurId, startTime, endTime, null, cancellationToken);
        if (hasOverlap)
        {
            return ServiceResult<Appointment>.Conflict("Erre az idosavra mar van foglalas.");
        }

        var customerUserId = request.CustomerUserId?.Trim();
        var guestName = request.CustomerName?.Trim();
        var guestPhone = request.CustomerPhone?.Trim();

        var appointmentCustomerId = string.Empty;
        string? appointmentGuestName = null;
        string? appointmentGuestPhone = null;

        if (!string.IsNullOrWhiteSpace(customerUserId))
        {
            var customerExists = await _customers
                .Find(x => x.UserId == customerUserId)
                .AnyAsync(cancellationToken);

            if (!customerExists)
            {
                customerExists = await _users
                    .Find(x => x.Id == customerUserId && x.Role == "customer")
                    .AnyAsync(cancellationToken);
            }

            if (!customerExists)
            {
                return ServiceResult<Appointment>.BadRequest("A valasztott vendeg nem talalhato.");
            }

            appointmentCustomerId = customerUserId;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(guestName) || string.IsNullOrWhiteSpace(guestPhone))
            {
                return ServiceResult<Appointment>.BadRequest("Kulso vendeghez nev es telefonszam szukseges.");
            }

            appointmentCustomerId = $"guest:{Guid.NewGuid():N}";
            appointmentGuestName = guestName;
            appointmentGuestPhone = guestPhone;
        }

        var appointment = new Appointment
        {
            CustomerId = appointmentCustomerId,
            GuestName = appointmentGuestName,
            GuestPhone = appointmentGuestPhone,
            MasseurId = masseurId,
            MassageTypeId = request.MassageTypeId,
            StartTime = startTime,
            EndTime = endTime,
            Status = "confirmed"
        };

        var created = await _repository.CreateAsync(appointment, cancellationToken);

        var availability = await _availabilities
            .Find(x => x.MasseurId == masseurId && x.StartTime <= startTime && x.EndTime >= endTime)
            .SortBy(x => x.StartTime)
            .FirstOrDefaultAsync(cancellationToken);

        if (availability is not null)
        {
            await SplitAvailabilityAsync(availability, startTime, endTime, cancellationToken);
        }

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
        entity.GuestName = appointment.GuestName;
        entity.GuestPhone = appointment.GuestPhone;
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

    private async Task<List<AppointmentListItem>> EnrichAppointmentsWithCustomerDetailsAsync(List<Appointment> appointments, CancellationToken cancellationToken)
    {
        if (appointments.Count == 0)
        {
            return [];
        }

        var customerIds = appointments
            .Select(x => x.CustomerId)
            .Where(id => !string.IsNullOrWhiteSpace(id) && !IsGuestCustomerId(id))
            .Distinct()
            .ToList();

        var customerProfiles = customerIds.Count == 0
            ? new List<Customer>()
            : await _customers
                .Find(Builders<Customer>.Filter.In(x => x.UserId, customerIds))
                .ToListAsync(cancellationToken);

        var users = customerIds.Count == 0
            ? new List<User>()
            : await _users
                .Find(Builders<User>.Filter.In(x => x.Id, customerIds))
                .ToListAsync(cancellationToken);

        var customersByUserId = customerProfiles
            .Where(customer => !string.IsNullOrWhiteSpace(customer.UserId))
            .ToDictionary(customer => customer.UserId!, customer => customer);

        var usersById = users
            .Where(user => !string.IsNullOrWhiteSpace(user.Id))
            .ToDictionary(user => user.Id!, user => user);

        var guestPhones = appointments
            .Select(x => NormalizePhone(x.GuestPhone))
            .Where(phone => !string.IsNullOrWhiteSpace(phone))
            .Distinct()
            .ToList();

        var noShowFilters = new List<FilterDefinition<Appointment>>();
        if (customerIds.Count > 0)
        {
            noShowFilters.Add(Builders<Appointment>.Filter.And(
                Builders<Appointment>.Filter.Eq(x => x.Status, "no_show"),
                Builders<Appointment>.Filter.In(x => x.CustomerId, customerIds)));
        }

        if (guestPhones.Count > 0)
        {
            noShowFilters.Add(Builders<Appointment>.Filter.And(
                Builders<Appointment>.Filter.Eq(x => x.Status, "no_show"),
                Builders<Appointment>.Filter.In(x => x.GuestPhone, guestPhones)));
        }

        var noShows = noShowFilters.Count == 0
            ? new List<Appointment>()
            : await _appointments
                .Find(Builders<Appointment>.Filter.Or(noShowFilters))
                .ToListAsync(cancellationToken);

        var noShowCountsByCustomerId = noShows
            .Where(x => !IsGuestCustomerId(x.CustomerId))
            .GroupBy(x => x.CustomerId)
            .ToDictionary(group => group.Key, group => group.Count());

        var noShowCountsByGuestPhone = noShows
            .Select(x => new { Phone = NormalizePhone(x.GuestPhone) })
            .Where(x => !string.IsNullOrWhiteSpace(x.Phone))
            .GroupBy(x => x.Phone)
            .ToDictionary(group => group.Key!, group => group.Count());

        return appointments.Select(appointment =>
        {
            if (IsGuestCustomerId(appointment.CustomerId))
            {
                var guestPhone = appointment.GuestPhone ?? string.Empty;
                return new AppointmentListItem
                {
                    Id = appointment.Id,
                    CustomerId = appointment.CustomerId,
                    MasseurId = appointment.MasseurId,
                    MassageTypeId = appointment.MassageTypeId,
                    StartTime = appointment.StartTime,
                    EndTime = appointment.EndTime,
                    Status = appointment.Status,
                    ExpiresAtUtc = appointment.ExpiresAtUtc,
                    Notes = appointment.Notes,
                    CreatedAt = appointment.CreatedAt,
                    UpdatedAt = appointment.UpdatedAt,
                    CustomerName = appointment.GuestName ?? "Kulso vendeg",
                    CustomerEmail = string.Empty,
                    CustomerPhone = guestPhone,
                    CustomerNoShowCount = noShowCountsByGuestPhone.GetValueOrDefault(NormalizePhone(guestPhone))
                };
            }

            customersByUserId.TryGetValue(appointment.CustomerId, out var customerProfile);
            usersById.TryGetValue(appointment.CustomerId, out var customerUser);
            var profileName = $"{customerProfile?.FirstName} {customerProfile?.LastName}".Trim();

            return new AppointmentListItem
            {
                Id = appointment.Id,
                CustomerId = appointment.CustomerId,
                MasseurId = appointment.MasseurId,
                MassageTypeId = appointment.MassageTypeId,
                StartTime = appointment.StartTime,
                EndTime = appointment.EndTime,
                Status = appointment.Status,
                ExpiresAtUtc = appointment.ExpiresAtUtc,
                Notes = appointment.Notes,
                CreatedAt = appointment.CreatedAt,
                UpdatedAt = appointment.UpdatedAt,
                CustomerName = !string.IsNullOrWhiteSpace(profileName)
                    ? profileName
                    : customerUser?.Username ?? "Ismeretlen vendeg",
                CustomerEmail = customerProfile?.Email ?? customerUser?.Email ?? string.Empty,
                CustomerPhone = customerProfile?.Phone ?? string.Empty,
                CustomerNoShowCount = noShowCountsByCustomerId.GetValueOrDefault(appointment.CustomerId)
            };
        }).ToList();
    }

    private static bool IsGuestCustomerId(string? customerId) =>
        customerId?.StartsWith("guest:", StringComparison.OrdinalIgnoreCase) == true;

    private static string NormalizePhone(string? phone) =>
        phone?.Trim() ?? string.Empty;

    private async Task<List<AppointmentListItem>> EnrichAppointmentsAsync(List<Appointment> appointments, CancellationToken cancellationToken)
    {
        if (appointments.Count == 0)
        {
            return [];
        }

        var customerIds = appointments
            .Select(x => x.CustomerId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        var customers = await _users
            .Find(Builders<User>.Filter.In(x => x.Id, customerIds))
            .ToListAsync(cancellationToken);

        var customersById = customers
            .Where(customer => !string.IsNullOrWhiteSpace(customer.Id))
            .ToDictionary(customer => customer.Id!, customer => customer);

        var noShows = await _appointments
            .Find(x => customerIds.Contains(x.CustomerId) && x.Status == "no_show")
            .ToListAsync(cancellationToken);

        var noShowCounts = noShows
            .GroupBy(x => x.CustomerId)
            .ToDictionary(group => group.Key, group => group.Count());

        return appointments.Select(appointment =>
        {
            customersById.TryGetValue(appointment.CustomerId, out var customer);

            return new AppointmentListItem
            {
                Id = appointment.Id,
                CustomerId = appointment.CustomerId,
                MasseurId = appointment.MasseurId,
                MassageTypeId = appointment.MassageTypeId,
                StartTime = appointment.StartTime,
                EndTime = appointment.EndTime,
                Status = appointment.Status,
                ExpiresAtUtc = appointment.ExpiresAtUtc,
                Notes = appointment.Notes,
                CreatedAt = appointment.CreatedAt,
                UpdatedAt = appointment.UpdatedAt,
                CustomerName = customer?.Username ?? "Ismeretlen vendég",
                CustomerEmail = customer?.Email ?? string.Empty,
                CustomerNoShowCount = noShowCounts.GetValueOrDefault(appointment.CustomerId)
            };
        }).ToList();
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

    private static DateTime TodayStartUtc()
    {
        var timeZone = GetBudapestTimeZone();
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);
        return TimeZoneInfo.ConvertTimeToUtc(localNow.Date, timeZone);
    }

    private static TimeZoneInfo GetBudapestTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Central Europe Standard Time");
        }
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
        var alreadyReleased = await _availabilities
            .Find(x =>
                x.MasseurId == appointment.MasseurId
                && x.StartTime == appointment.StartTime
                && x.EndTime == appointment.EndTime)
            .AnyAsync(cancellationToken);

        if (alreadyReleased)
        {
            return;
        }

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
