using MassageProject.Api.Models;
using MongoDB.Driver;

namespace MassageProject.Api.Data;

public static class SeedData
{
    public const string DemoMasseurEmail = "masszor@example.com";
    public const string DemoMasseurPassword = "Masszor123!";

    private const string DemoMasseurId = "665000000000000000000001";
    private const string DemoMasseurPasswordHash = "v1.100000.AQIDBAUGBwgJCgsMDQ4PEA==.nG+WNmaMpU54wZwHjkonFn3ZMS37hLeabv8nt65Hx6s=";

    public static async Task EnsureDemoDataAsync(IMongoDatabase database, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var users = database.GetCollection<User>("users");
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
                .SetOnInsert(x => x.UserId, DemoMasseurId)
                .SetOnInsert(x => x.FirstName, "Demo")
                .SetOnInsert(x => x.LastName, "Masszor")
                .SetOnInsert(x => x.Email, DemoMasseurEmail)
                .SetOnInsert(x => x.Phone, "+36 30 000 0000")
                .SetOnInsert(x => x.Specialties, new List<string> { "svédmasszázs", "sportmasszázs", "relax masszázs" })
                .SetOnInsert(x => x.Active, true)
                .SetOnInsert(x => x.CreatedAt, now)
                .SetOnInsert(x => x.UpdatedAt, now),
            new UpdateOptions { IsUpsert = true },
            cancellationToken);

        var massageTypes = database.GetCollection<MassageType>("massagetypes");
        await UpsertMassageTypeAsync(massageTypes, "Relax masszázs", "Lazító, regeneráló kezelés.", 60, 12000, now, cancellationToken);
        await UpsertMassageTypeAsync(massageTypes, "Sportmasszázs", "Célzott, intenzívebb kezelés.", 90, 18000, now, cancellationToken);
        await UpsertMassageTypeAsync(massageTypes, "Rövid hátmasszázs", "Gyors felfrissülés.", 30, 8000, now, cancellationToken);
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
