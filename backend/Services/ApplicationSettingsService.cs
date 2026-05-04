using MassageProject.Api.Contracts.Admin;
using MassageProject.Api.Models;
using MongoDB.Driver;

namespace MassageProject.Api.Services;

public sealed class ApplicationSettingsService : IApplicationSettingsService
{
    private const string SettingsId = "665000000000000000000100";
    private readonly IMongoCollection<ApplicationSettings> _settings;

    public ApplicationSettingsService(IMongoDatabase database)
    {
        _settings = database.GetCollection<ApplicationSettings>("applicationsettings");
    }

    public async Task<ApplicationSettings> GetAsync(CancellationToken cancellationToken)
    {
        var settings = await _settings.Find(x => x.Id == SettingsId).FirstOrDefaultAsync(cancellationToken);
        if (settings is not null)
        {
            return settings;
        }

        var now = DateTime.UtcNow;
        settings = new ApplicationSettings
        {
            Id = SettingsId,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _settings.InsertOneAsync(settings, cancellationToken: cancellationToken);
        return settings;
    }

    public async Task<ServiceResult<ApplicationSettings>> UpdateAsync(UpdateApplicationSettingsRequest request, CancellationToken cancellationToken)
    {
        if (request.AvailabilityMinAdvanceHours > request.AvailabilityMaxAdvanceDays * 24)
        {
            return ServiceResult<ApplicationSettings>.BadRequest("A minimum felveteli ido nem lehet nagyobb, mint a maximum elore tervezheto idotartam.");
        }

        var settings = await GetAsync(cancellationToken);
        settings.AvailabilityMinAdvanceHours = request.AvailabilityMinAdvanceHours;
        settings.AvailabilityMaxAdvanceDays = request.AvailabilityMaxAdvanceDays;
        settings.AvailabilityCancellationDeadlineHours = request.AvailabilityCancellationDeadlineHours;
        settings.UpdatedAt = DateTime.UtcNow;

        await _settings.ReplaceOneAsync(x => x.Id == settings.Id, settings, cancellationToken: cancellationToken);
        return ServiceResult<ApplicationSettings>.Success(settings);
    }
}
