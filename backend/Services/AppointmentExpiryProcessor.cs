using MassageProject.Api.Models;
using MassageProject.Api.Settings;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace MassageProject.Api.Services;

public sealed class AppointmentExpiryProcessor(
    IMongoDatabase database,
    TimeProvider clock,
    IOptions<AppointmentExpirySettings> options)
{
    private readonly IMongoCollection<Appointment> _appointments = database.GetCollection<Appointment>("appointment");
    private readonly IMongoCollection<Availability> _availabilities = database.GetCollection<Availability>("availability");
    // One processor per API process: timer cycles and local callers cannot overlap.
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<int> ProcessAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var completed = 0;
            var unfinished = await _appointments
                .Find(x => x.Status == "cancelled" && x.ExpiryReleasePending)
                .Limit(options.Value.BatchSize)
                .ToListAsync(cancellationToken);

            foreach (var appointment in unfinished)
            {
                await ReleaseAsync(appointment, now, cancellationToken);
                completed++;
            }

            var expiredFilter = Builders<Appointment>.Filter.Where(x =>
                x.Status == "pending" && x.ExpiresAtUtc != null && x.ExpiresAtUtc <= now);
            var expired = await _appointments.Find(expiredFilter)
                .SortBy(x => x.ExpiresAtUtc)
                .Limit(options.Value.BatchSize)
                .ToListAsync(cancellationToken);

            foreach (var appointment in expired)
            {
                // Recheck the state at the write: a confirmed appointment must not expire.
                var claimed = await _appointments.UpdateOneAsync(
                    expiredFilter & Builders<Appointment>.Filter.Eq(x => x.Id, appointment.Id),
                    Builders<Appointment>.Update
                        .Set(x => x.Status, "cancelled")
                        .Set(x => x.ExpiryReleasePending, true)
                        .Set(x => x.UpdatedAt, now),
                    cancellationToken: cancellationToken);
                if (claimed.ModifiedCount == 0)
                {
                    continue;
                }

                await ReleaseAsync(appointment, now, cancellationToken);
                completed++;
            }

            return completed;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task ReleaseAsync(Appointment appointment, DateTime now, CancellationToken cancellationToken)
    {
        // The appointment ID is also the released slot's ID, making retries an upsert.
        // HasOverlapAsync keeps this interval blocked until the marker is cleared.
        await _availabilities.UpdateOneAsync(
            x => x.Id == appointment.Id,
            Builders<Availability>.Update
                .SetOnInsert(x => x.MasseurId, appointment.MasseurId)
                .SetOnInsert(x => x.StartTime, appointment.StartTime)
                .SetOnInsert(x => x.EndTime, appointment.EndTime)
                .SetOnInsert(x => x.Notes, "Lejart foglalasi idosav")
                .SetOnInsert(x => x.CreatedAt, now)
                .SetOnInsert(x => x.UpdatedAt, now),
            new UpdateOptions { IsUpsert = true }, cancellationToken);

        await _appointments.UpdateOneAsync(
            x => x.Id == appointment.Id && x.Status == "cancelled" && x.ExpiryReleasePending,
            Builders<Appointment>.Update
                .Unset(x => x.ExpiryReleasePending)
                .Unset(x => x.ExpiresAtUtc)
                .Set(x => x.UpdatedAt, now),
            cancellationToken: cancellationToken);
    }
}
