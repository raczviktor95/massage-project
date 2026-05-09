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
    private const int DemoReviewCustomerCount = 1000;
    private const string DemoCustomerPasswordHash = "v1.100000.AQIDBAUGBwgJCgsMDQ4PEA==.BWKujij3nzns6q1fnMV1svxzDlpNvHsmCGDzbEDlCdU=";

    public static async Task EnsureDemoDataAsync(IMongoDatabase database, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        await EnsureAppointmentValidatorAsync(database, cancellationToken);
        await EnsureMasseurReviewIndexesAsync(database, cancellationToken);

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

        // The standalone Mongo seed may add extra test types; keep them instead of
        // narrowing the profile back to only the startup demo records.
        var existingDemoMasseurTypeIds = await masseurs
            .Find(x => x.Email == DemoMasseurEmail)
            .Project(x => x.MassageTypeIds)
            .FirstOrDefaultAsync(cancellationToken) ?? [];

        var assignedMassageTypeIds = existingDemoMasseurTypeIds
            .Concat(demoMassageTypeIds)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        await masseurs.UpdateOneAsync(
            x => x.Email == DemoMasseurEmail,
            Builders<Masseur>.Update
                .Set(x => x.MassageTypeIds, assignedMassageTypeIds)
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

        await EnsureDemoReviewCustomersAndReviewsAsync(database, now, cancellationToken);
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

    private static async Task EnsureMasseurReviewIndexesAsync(IMongoDatabase database, CancellationToken cancellationToken)
    {
        var reviews = database.GetCollection<MasseurReview>("masseurreviews");
        var indexes = new[]
        {
            new CreateIndexModel<MasseurReview>(
                Builders<MasseurReview>.IndexKeys
                    .Ascending(x => x.MasseurId)
                    .Ascending(x => x.CustomerId),
                new CreateIndexOptions { Unique = true }),
            new CreateIndexModel<MasseurReview>(
                Builders<MasseurReview>.IndexKeys.Ascending(x => x.MasseurId))
        };

        await reviews.Indexes.CreateManyAsync(indexes, cancellationToken);
    }

    private static async Task EnsureDemoReviewCustomersAndReviewsAsync(IMongoDatabase database, DateTime now, CancellationToken cancellationToken)
    {
        var users = database.GetCollection<User>("users");
        var customers = database.GetCollection<Customer>("customers");
        var masseurs = database.GetCollection<Masseur>("masseur");
        var reviews = database.GetCollection<MasseurReview>("masseurreviews");

        var activeMasseurs = await masseurs
            .Find(x => x.Active && x.UserId != null && x.UserId != string.Empty)
            .SortBy(x => x.UserId)
            .ToListAsync(cancellationToken);

        if (activeMasseurs.Count == 0)
        {
            return;
        }

        var firstNames = new[]
        {
            "Anna", "Bence", "Csilla", "Dániel", "Eszter", "Ferenc", "Gréta", "Hanna", "István", "Júlia",
            "Kata", "Levente", "Márk", "Nóra", "Orsolya", "Péter", "Réka", "Sára", "Tamás", "Viktor",
            "Zsófia", "Ádám", "Emese", "Gábor", "Lilla"
        };
        var lastNames = new[]
        {
            "Kovács", "Nagy", "Tóth", "Szabó", "Horváth", "Varga", "Kiss", "Molnár", "Németh", "Farkas",
            "Balogh", "Papp", "Takács", "Juhász", "Lakatos", "Mészáros", "Oláh", "Simon", "Rácz", "Fekete"
        };

        var fiveStarComments = new[]
        {
            "Nagyon figyelmes volt, végig éreztem, hogy rám szabja a kezelést.",
            "A masszázs után sokkal könnyebbnek éreztem a hátamat és a vállamat.",
            "Pont jó erősséggel dolgozott, profi és nyugodt hangulatot teremtett.",
            "Kellemes, alapos kezelés volt, biztosan fogok még időpontot kérni.",
            "Ritkán lazulok el ennyire gyorsan, nagyon jó élmény volt.",
            "Minden feszültség eltűnt a nyakamból, csak ajánlani tudom.",
            "Barátságos, pontos és nagyon alapos masszőr, szuper tapasztalat.",
            "A kezelés után még másnap is sokkal jobb volt a közérzetem."
        };
        var fourStarComments = new[]
        {
            "Nagyon jó kezelés volt, egy kicsit hosszabb ráhangolódás jól esett volna.",
            "Alapos és kedves masszőr, összességében elégedetten távoztam.",
            "Jó erősségű masszázs volt, a vállam sokat lazult tőle.",
            "Korrekt, nyugodt kezelés, szívesen visszamennék máskor is.",
            "Jól esett a masszázs, különösen a hát és nyak területén volt hatásos.",
            "Figyelmesen dolgozott, a kezelés végére érezhetően oldódtam."
        };
        var threeStarComments = new[]
        {
            "Rendben volt a kezelés, de nekem kicsit erősebb masszázsra lett volna szükségem.",
            "Korrekt élmény volt, bár néhány ponton lehetett volna alaposabb.",
            "A hangulat nyugodt volt, a kezelés hatása közepesnek érződött.",
            "Nem volt rossz, de legközelebb pontosabban jelzem majd, mire van szükségem."
        };
        var lowStarComments = new[]
        {
            "Udvarias volt, de a masszázs erőssége nem igazán találta el az igényeimet.",
            "A kezelés rendben lezajlott, de számomra kevésbé volt hatásos.",
            "Nekem most nem ez volt a legjobb választás, ettől függetlenül korrekt volt."
        };

        var random = new Random(20260506);
        var userWrites = new List<WriteModel<User>>(DemoReviewCustomerCount);
        var customerWrites = new List<WriteModel<Customer>>(DemoReviewCustomerCount);
        var reviewWrites = new List<WriteModel<MasseurReview>>(DemoReviewCustomerCount);

        for (var i = 1; i <= DemoReviewCustomerCount; i++)
        {
            var userId = $"667100000000000000{i:x6}";
            var customerId = $"667200000000000000{i:x6}";
            var reviewId = $"667300000000000000{i:x6}";
            var firstName = firstNames[random.Next(firstNames.Length)];
            var lastName = lastNames[random.Next(lastNames.Length)];
            var customerName = $"{firstName} {lastName}";
            var email = $"teszt-vendeg-{i:0000}@example.com";
            var createdAt = now.AddDays(-random.Next(1, 240)).AddHours(-random.Next(0, 24));
            var masseur = activeMasseurs[(i * 17 + random.Next(activeMasseurs.Count)) % activeMasseurs.Count];
            var rating = masseur.UserId == DemoMasseurId ? 5 : DemoRating(random);
            var comment = DemoCommentFor(rating, random, fiveStarComments, fourStarComments, threeStarComments, lowStarComments);

            userWrites.Add(new UpdateOneModel<User>(
                Builders<User>.Filter.Eq(x => x.Id, userId),
                Builders<User>.Update
                    .SetOnInsert(x => x.Id, userId)
                    .SetOnInsert(x => x.Username, $"{customerName} #{i:0000}")
                    .SetOnInsert(x => x.Email, email)
                    .SetOnInsert(x => x.PasswordHash, DemoCustomerPasswordHash)
                    .SetOnInsert(x => x.Role, "customer")
                    .SetOnInsert(x => x.CreatedAt, createdAt)
                    .SetOnInsert(x => x.UpdatedAt, createdAt))
            { IsUpsert = true });

            customerWrites.Add(new UpdateOneModel<Customer>(
                Builders<Customer>.Filter.Eq(x => x.UserId, userId),
                Builders<Customer>.Update
                    .SetOnInsert(x => x.Id, customerId)
                    .SetOnInsert(x => x.UserId, userId)
                    .SetOnInsert(x => x.FirstName, firstName)
                    .SetOnInsert(x => x.LastName, lastName)
                    .SetOnInsert(x => x.Email, email)
                    .SetOnInsert(x => x.Phone, $"+36 30 {1000000 + i}")
                    .SetOnInsert(x => x.CreatedAt, createdAt)
                    .SetOnInsert(x => x.UpdatedAt, createdAt))
            { IsUpsert = true });

            reviewWrites.Add(new UpdateOneModel<MasseurReview>(
                Builders<MasseurReview>.Filter.Eq(x => x.Id, reviewId),
                Builders<MasseurReview>.Update
                    .SetOnInsert(x => x.Id, reviewId)
                    .SetOnInsert(x => x.MasseurId, masseur.UserId!)
                    .SetOnInsert(x => x.CustomerId, userId)
                    .SetOnInsert(x => x.CustomerName, customerName)
                    .SetOnInsert(x => x.Rating, rating)
                    .SetOnInsert(x => x.Comment, comment)
                    .SetOnInsert(x => x.CreatedAt, createdAt)
                    .SetOnInsert(x => x.UpdatedAt, createdAt))
            { IsUpsert = true });
        }

        await users.BulkWriteAsync(userWrites, new BulkWriteOptions { IsOrdered = false }, cancellationToken);
        await customers.BulkWriteAsync(customerWrites, new BulkWriteOptions { IsOrdered = false }, cancellationToken);
        await reviews.BulkWriteAsync(reviewWrites, new BulkWriteOptions { IsOrdered = false }, cancellationToken);

        await reviews.UpdateManyAsync(
            Builders<MasseurReview>.Filter.Eq(x => x.MasseurId, DemoMasseurId)
            & Builders<MasseurReview>.Filter.Regex(x => x.CustomerId, new BsonRegularExpression("^667100")),
            Builders<MasseurReview>.Update
                .Set(x => x.Rating, 5)
                .Set(x => x.UpdatedAt, now),
            cancellationToken: cancellationToken);
    }

    private static int DemoRating(Random random)
    {
        var roll = random.Next(100);
        return roll switch
        {
            < 62 => 5,
            < 88 => 4,
            < 97 => 3,
            < 99 => 2,
            _ => 1
        };
    }

    private static string DemoCommentFor(
        int rating,
        Random random,
        IReadOnlyList<string> fiveStarComments,
        IReadOnlyList<string> fourStarComments,
        IReadOnlyList<string> threeStarComments,
        IReadOnlyList<string> lowStarComments)
    {
        return rating switch
        {
            5 => fiveStarComments[random.Next(fiveStarComments.Count)],
            4 => fourStarComments[random.Next(fourStarComments.Count)],
            3 => threeStarComments[random.Next(threeStarComments.Count)],
            _ => lowStarComments[random.Next(lowStarComments.Count)]
        };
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
