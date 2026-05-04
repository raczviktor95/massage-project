using MassageProject.Api.Models;
using MongoDB.Driver;

namespace MassageProject.Api.Data;

public static class SeedData
{
    public const string DemoAdminEmail = "admin@example.com";
    public const string DemoAdminPassword = "Admin123!";
    public const string DemoMasseurEmail = "masszor@example.com";
    public const string DemoMasseurPassword = "Masszor123!";

    private const string DemoAdminId = "665000000000000000000000";
    private const string DemoMasseurId = "665000000000000000000001";
    private const string DemoSettingsId = "665000000000000000000100";
    private const string DemoAdminPasswordHash = "v1.100000.AQIDBAUGBwgJCgsMDQ4PEA==.HcXuAK10SjWLJPp2fjPLGDZzYBUHjuLTj/VUPgmfEuE=";
    private const string DemoMasseurPasswordHash = "v1.100000.AQIDBAUGBwgJCgsMDQ4PEA==.nG+WNmaMpU54wZwHjkonFn3ZMS37hLeabv8nt65Hx6s=";

    public static async Task EnsureDemoDataAsync(IMongoDatabase database, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var users = database.GetCollection<User>("users");
        await users.UpdateOneAsync(
            x => x.Email == DemoAdminEmail,
            Builders<User>.Update
                .SetOnInsert(x => x.Id, DemoAdminId)
                .SetOnInsert(x => x.CreatedAt, now)
                .Set(x => x.Username, "Demo Admin")
                .Set(x => x.Email, DemoAdminEmail)
                .Set(x => x.PasswordHash, DemoAdminPasswordHash)
                .Set(x => x.Role, "admin")
                .Set(x => x.UpdatedAt, now),
            new UpdateOptions { IsUpsert = true },
            cancellationToken);

        await users.UpdateOneAsync(
            x => x.Email == DemoMasseurEmail,
            Builders<User>.Update
                .SetOnInsert(x => x.Id, DemoMasseurId)
                .SetOnInsert(x => x.CreatedAt, now)
                .Set(x => x.Username, "Demo Masszor")
                .Set(x => x.Email, DemoMasseurEmail)
                .Set(x => x.PasswordHash, DemoMasseurPasswordHash)
                .Set(x => x.Role, "masseur")
                .Set(x => x.UpdatedAt, now),
            new UpdateOptions { IsUpsert = true },
            cancellationToken);

        var masseurs = database.GetCollection<Masseur>("masseur");
        await masseurs.UpdateOneAsync(
            x => x.Email == DemoMasseurEmail,
            Builders<Masseur>.Update
                .Set(x => x.UserId, DemoMasseurId)
                .SetOnInsert(x => x.FirstName, "Demo")
                .SetOnInsert(x => x.LastName, "Masszor")
                .SetOnInsert(x => x.Email, DemoMasseurEmail)
                .SetOnInsert(x => x.Phone, "+36 30 000 0000")
                .SetOnInsert(x => x.Description, "Nyugodt, figyelmes kezelésekkel segítek lelassulni és regenerálódni. A vendég állapotához igazítom a masszázs erősségét és fókuszát.")
                .SetOnInsert(x => x.Specialties, new List<string> { "svédmasszázs", "sportmasszázs", "relax masszázs" })
                .SetOnInsert(x => x.Active, true)
                .SetOnInsert(x => x.CreatedAt, now)
                .SetOnInsert(x => x.UpdatedAt, now),
            new UpdateOptions { IsUpsert = true },
            cancellationToken);

        var massageTypes = database.GetCollection<MassageType>("massagetypes");
        var demoMassageTypeNames = new[] { "Relax masszázs", "Sportmasszázs", "Rövid hátmasszázs" };
        await UpsertMassageTypeAsync(massageTypes, "Relax masszázs", "Lazító, regeneráló kezelés.", 60, 12000, now, cancellationToken);
        await UpsertMassageTypeAsync(massageTypes, "Sportmasszázs", "Célzott, intenzívebb kezelés.", 90, 18000, now, cancellationToken);
        await UpsertMassageTypeAsync(massageTypes, "Rövid hátmasszázs", "Gyors felfrissülés.", 30, 8000, now, cancellationToken);

        var demoMassageTypeIds = (await massageTypes
            .Find(x => demoMassageTypeNames.Contains(x.Name))
            .Project(x => x.Id)
            .ToListAsync(cancellationToken))
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .ToList();

        await masseurs.UpdateOneAsync(
            x => x.Email == DemoMasseurEmail,
            Builders<Masseur>.Update
                .Set(x => x.MassageTypeIds, demoMassageTypeIds)
                .Set(x => x.UpdatedAt, now),
            cancellationToken: cancellationToken);

        var settings = database.GetCollection<ApplicationSettings>("applicationsettings");
        await settings.UpdateOneAsync(
            x => x.Id == DemoSettingsId,
            Builders<ApplicationSettings>.Update
                .SetOnInsert(x => x.Id, DemoSettingsId)
                .SetOnInsert(x => x.AvailabilityMinAdvanceHours, 24)
                .SetOnInsert(x => x.AvailabilityMaxAdvanceDays, 90)
                .SetOnInsert(x => x.AvailabilityCancellationDeadlineHours, 24)
                .SetOnInsert(x => x.CreatedAt, now)
                .Set(x => x.UpdatedAt, now),
            new UpdateOptions { IsUpsert = true },
            cancellationToken);
    }

    private static async Task UpsertMassageTypeAsync(
        IMongoCollection<MassageType> collection,
        string name,
        string description,
        int durationMinutes,
        decimal price,
        DateTime now,
        CancellationToken cancellationToken)
    {
        await collection.UpdateOneAsync(
            x => x.Name == name,
            Builders<MassageType>.Update
                .Set(x => x.MasseurId, string.Empty)
                .SetOnInsert(x => x.Name, name)
                .SetOnInsert(x => x.Description, description)
                .SetOnInsert(x => x.DurationMinutes, durationMinutes)
                .SetOnInsert(x => x.Price, price)
                .SetOnInsert(x => x.Active, true)
                .SetOnInsert(x => x.CreatedAt, now)
                .SetOnInsert(x => x.UpdatedAt, now),
            new UpdateOptions { IsUpsert = true },
            cancellationToken);
    }
}
