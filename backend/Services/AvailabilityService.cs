using MassageProject.Api.Data;
using MassageProject.Api.Extensions;
using MassageProject.Api.Models;
using MongoDB.Driver;

namespace MassageProject.Api.Services;

public sealed class AvailabilityService : IAvailabilityService
{
    private readonly IMongoRepository<Availability> _repository;
    private readonly IMongoCollection<Availability> _availabilities;
    private readonly IApplicationSettingsService _settingsService;

    public AvailabilityService(IMongoRepository<Availability> repository, IMongoDatabase database, IApplicationSettingsService settingsService)
    {
        _repository = repository;
        _availabilities = database.GetCollection<Availability>("availability");
        _settingsService = settingsService;
    }

    public async Task<IReadOnlyCollection<Availability>> ListFutureAsync(CancellationToken cancellationToken)
    {
        var items = await _availabilities
            .Find(x => x.EndTime > DateTime.UtcNow)
            .SortBy(x => x.StartTime)
            .ToListAsync(cancellationToken);

        return Deduplicate(items);
    }

    public async Task<IReadOnlyCollection<Availability>> ListFutureForMasseurAsync(string masseurId, CancellationToken cancellationToken)
    {
        var items = await _availabilities
            .Find(x => x.MasseurId == masseurId && x.EndTime > DateTime.UtcNow)
            .SortBy(x => x.StartTime)
            .ToListAsync(cancellationToken);

        return Deduplicate(items);
    }

    public async Task<ServiceResult<Availability>> CreateAsync(string masseurId, Availability entity, CancellationToken cancellationToken)
    {
        var startTime = entity.StartTime.ToUtc();
        var endTime = entity.EndTime.ToUtc();
        var now = DateTime.UtcNow;
        var settings = await _settingsService.GetAsync(cancellationToken);

        if (endTime <= startTime)
        {
            return ServiceResult<Availability>.BadRequest("A vegidopontnak a kezdo idopont utan kell lennie.");
        }

        if (startTime < now.AddHours(settings.AvailabilityMinAdvanceHours))
        {
            return ServiceResult<Availability>.BadRequest($"Uj elerhetoseg legkorabban {settings.AvailabilityMinAdvanceHours} oraval kesobbre hozhato letre.");
        }

        if (endTime > now.AddDays(settings.AvailabilityMaxAdvanceDays))
        {
            return ServiceResult<Availability>.BadRequest($"Uj elerhetoseg legfeljebb {settings.AvailabilityMaxAdvanceDays} nappal kesobbre hozhato letre.");
        }

        var overlaps = await _availabilities.Find(x =>
                x.MasseurId == masseurId
                && x.StartTime < endTime
                && x.EndTime > startTime)
            .AnyAsync(cancellationToken);

        if (overlaps)
        {
            return ServiceResult<Availability>.Conflict("Ez az elerhetoseg atfed egy mar rogzitett intervallummal.");
        }

        var availability = new Availability
        {
            MasseurId = masseurId,
            StartTime = startTime,
            EndTime = endTime,
            Notes = entity.Notes
        };

        var created = await _repository.CreateAsync(availability, cancellationToken);
        return ServiceResult<Availability>.Success(created);
    }

    public async Task<ServiceResult> UpdateAsync(string id, Availability entity, string userId, string role, CancellationToken cancellationToken)
    {
        var availability = await _repository.GetByIdAsync(id, cancellationToken);
        if (availability is null)
        {
            return ServiceResult.NotFound();
        }

        if (!IsAdmin(role) && availability.MasseurId != userId)
        {
            return ServiceResult.Forbid();
        }

        entity.MasseurId = availability.MasseurId;
        var updated = await _repository.UpdateAsync(id, entity, cancellationToken);
        return updated ? ServiceResult.Success() : ServiceResult.NotFound();
    }

    public async Task<ServiceResult> DeleteAsync(string id, string userId, string role, CancellationToken cancellationToken)
    {
        var availability = await _repository.GetByIdAsync(id, cancellationToken);
        if (availability is null)
        {
            return ServiceResult.NotFound();
        }

        if (!IsAdmin(role) && availability.MasseurId != userId)
        {
            return ServiceResult.Forbid();
        }

        if (!IsAdmin(role))
        {
            var settings = await _settingsService.GetAsync(cancellationToken);
            if (availability.StartTime < DateTime.UtcNow.AddHours(settings.AvailabilityCancellationDeadlineHours))
            {
                return ServiceResult.BadRequest($"Az idosav legkesobb {settings.AvailabilityCancellationDeadlineHours} oraval a kezdes elott torolheto.");
            }
        }

        var deleted = await _repository.DeleteAsync(id, cancellationToken);
        return deleted ? ServiceResult.Success() : ServiceResult.NotFound();
    }

    private static bool IsAdmin(string role) =>
        string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyCollection<Availability> Deduplicate(IEnumerable<Availability> availabilities) =>
        availabilities
            .GroupBy(x => new { x.MasseurId, x.StartTime, x.EndTime })
            .Select(group => group.First())
            .ToList();
}
