using MassageProject.Api.Models;
using MongoDB.Bson;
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
        await EnsureAppointmentValidatorAsync(database, cancellationToken);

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
                .Set(x => x.Username, "Demo Masszőr")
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
                .SetOnInsert(x => x.LastName, "Masszőr")
                .SetOnInsert(x => x.Email, DemoMasseurEmail)
                .SetOnInsert(x => x.Phone, "+36 30 000 0000")
                .Set(x => x.Description, "Nyugodt, figyelmes kezelésekkel segítek lelassulni és regenerálódni. A vendég állapotához igazítom a masszázs erősségét és fókuszát.")
                .Set(x => x.ImageUrl, SeedImages.DataUrlFor("masseur-profile.png"))
                .SetOnInsert(x => x.Specialties, new List<string> { "svédmasszázs", "sportmasszázs", "relax masszázs" })
                .SetOnInsert(x => x.Active, true)
                .SetOnInsert(x => x.CreatedAt, now)
                .Set(x => x.UpdatedAt, now),
            new UpdateOptions { IsUpsert = true },
            cancellationToken);

        var massageTypes = database.GetCollection<MassageType>("massagetypes");
        var demoMassageTypeNames = new[] { "Relax masszázs", "Sportmasszázs", "Rövid hátmasszázs" };
        await UpsertMassageTypeAsync(massageTypes, "Relax masszázs", "Lazító, regeneráló kezelés.", 60, 12000, SeedImages.DataUrlFor("massage-relax.png"), now, cancellationToken);
        await UpsertMassageTypeAsync(massageTypes, "Sportmasszázs", "Célzott, intenzívebb kezelés.", 90, 18000, SeedImages.DataUrlFor("massage-sport.png"), now, cancellationToken);
        await UpsertMassageTypeAsync(massageTypes, "Rövid hátmasszázs", "Gyors felfrissülés.", 30, 8000, SeedImages.DataUrlFor("massage-back.png"), now, cancellationToken);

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

        var articles = database.GetCollection<Article>("articles");
        await UpsertArticleAsync(
            articles,
            "Mikor érdemes relax masszázst választani?",
            "Rövid útmutató a lazító kezeléshez és a regenerációhoz.",
            "<p>A relax masszázs akkor jó választás, ha feszültebb időszakon mész keresztül, keveset pihensz, vagy szeretnél tudatosan lelassítani.</p><p>A kezelés célja a keringés támogatása, az izmok finom lazítása és a nyugodtabb testérzet visszahozása.</p>",
            SeedImages.DataUrlFor("article-relax.png"),
            now.AddDays(-2),
            cancellationToken);
        await UpsertArticleAsync(
            articles,
            "Sportmasszázs edzés mellett",
            "Mire figyelj, ha aktívan sportolsz és masszázsra mennél.",
            "<p>A sportmasszázs célzottabb, intenzívebb kezelés, amely segíthet a túlterhelt területek fellazításában.</p><p>Edzés után érdemes elegendő folyadékot inni, és időt hagyni a testednek a regenerációra.</p>",
            SeedImages.DataUrlFor("article-sport.png"),
            now.AddDays(-5),
            cancellationToken);
    }

    private static async Task EnsureAppointmentValidatorAsync(IMongoDatabase database, CancellationToken cancellationToken)
    {
        var command = new BsonDocument
        {
            { "collMod", "appointment" },
            {
                "validator",
                new BsonDocument
                {
                    {
                        "$jsonSchema",
                        new BsonDocument
                        {
                            { "bsonType", "object" },
                            { "required", new BsonArray { "customerId", "masseurId", "massageTypeId", "startTime", "endTime", "status", "createdAt" } },
                            {
                                "properties",
                                new BsonDocument
                                {
                                    { "customerId", new BsonDocument("bsonType", "string") },
                                    { "guestName", new BsonDocument("bsonType", "string") },
                                    { "guestPhone", new BsonDocument("bsonType", "string") },
                                    { "masseurId", new BsonDocument("bsonType", "string") },
                                    { "massageTypeId", new BsonDocument("bsonType", "string") },
                                    { "startTime", new BsonDocument("bsonType", "date") },
                                    { "endTime", new BsonDocument("bsonType", "date") },
                                    { "status", new BsonDocument("enum", new BsonArray { "pending", "confirmed", "cancelled", "completed", "no_show" }) },
                                    { "expiresAtUtc", new BsonDocument("bsonType", "date") },
                                    { "notes", new BsonDocument("bsonType", "string") },
                                    { "createdAt", new BsonDocument("bsonType", "date") },
                                    { "updatedAt", new BsonDocument("bsonType", "date") }
                                }
                            }
                        }
                    }
                }
            }
        };

        try
        {
            await database.RunCommandAsync<BsonDocument>(command, cancellationToken: cancellationToken);
        }
        catch (MongoCommandException ex) when (ex.CodeName == "NamespaceNotFound")
        {
            // The init script creates the collection in Docker. Local empty databases can still start without it.
        }
    }

    private static async Task UpsertMassageTypeAsync(
        IMongoCollection<MassageType> collection,
        string name,
        string description,
        int durationMinutes,
        decimal price,
        string imageUrl,
        DateTime now,
        CancellationToken cancellationToken)
    {
        await collection.UpdateOneAsync(
            x => x.Name == name,
            Builders<MassageType>.Update
                .Set(x => x.MasseurId, string.Empty)
                .SetOnInsert(x => x.Name, name)
                .SetOnInsert(x => x.Description, description)
                .Set(x => x.ImageUrl, imageUrl)
                .SetOnInsert(x => x.DurationMinutes, durationMinutes)
                .SetOnInsert(x => x.Price, price)
                .SetOnInsert(x => x.Active, true)
                .SetOnInsert(x => x.CreatedAt, now)
                .Set(x => x.UpdatedAt, now),
            new UpdateOptions { IsUpsert = true },
            cancellationToken);
    }

    private static async Task UpsertArticleAsync(
        IMongoCollection<Article> collection,
        string title,
        string summary,
        string htmlContent,
        string imageUrl,
        DateTime publishedAtUtc,
        CancellationToken cancellationToken)
    {
        await collection.UpdateOneAsync(
            x => x.Title == title,
            Builders<Article>.Update
                .SetOnInsert(x => x.Title, title)
                .Set(x => x.Summary, summary)
                .Set(x => x.HtmlContent, htmlContent)
                .Set(x => x.ImageUrl, imageUrl)
                .Set(x => x.Active, true)
                .Set(x => x.PublishedAtUtc, publishedAtUtc)
                .SetOnInsert(x => x.CreatedAt, publishedAtUtc)
                .Set(x => x.UpdatedAt, DateTime.UtcNow),
            new UpdateOptions { IsUpsert = true },
            cancellationToken);
    }
}
