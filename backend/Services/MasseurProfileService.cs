using MassageProject.Api.Contracts.Masseurs;
using MassageProject.Api.Models;
using MongoDB.Driver;

namespace MassageProject.Api.Services;

public sealed class MasseurProfileService : IMasseurProfileService
{
    private readonly IMongoCollection<Masseur> _masseurs;
    private readonly IMongoCollection<MassageType> _massageTypes;
    private readonly IMongoCollection<User> _users;

    public MasseurProfileService(IMongoDatabase database)
    {
        _masseurs = database.GetCollection<Masseur>("masseur");
        _massageTypes = database.GetCollection<MassageType>("massagetypes");
        _users = database.GetCollection<User>("users");
    }

    public async Task<ServiceResult<Masseur>> GetCurrentProfileAsync(string userId, string? email, string? username, CancellationToken cancellationToken)
    {
        var masseur = await EnsureProfileAsync(userId, email, username, cancellationToken);
        return ServiceResult<Masseur>.Success(masseur);
    }

    public async Task<ServiceResult> UpdateCurrentProfileDescriptionAsync(string userId, string? email, string? username, UpdateMasseurDescriptionRequest? request, CancellationToken cancellationToken)
    {
        var masseur = await EnsureProfileAsync(userId, email, username, cancellationToken);
        var description = string.IsNullOrWhiteSpace(request?.Description)
            ? null
            : request.Description.Trim();

        var result = await _masseurs.UpdateOneAsync(
            x => x.Id == masseur.Id,
            Builders<Masseur>.Update
                .Set(x => x.UserId, userId)
                .Set(x => x.Description, description)
                .Set(x => x.UpdatedAt, DateTime.UtcNow),
            cancellationToken: cancellationToken);

        return result.MatchedCount > 0
            ? ServiceResult.Success()
            : ServiceResult.NotFound("Nem sikerult frissiteni a masszor profilt.");
    }

    public async Task<ServiceResult> UpdateCurrentProfileAsync(string userId, string? email, string? username, UpdateMasseurProfileRequest? request, CancellationToken cancellationToken)
    {
        var masseur = await EnsureProfileAsync(userId, email, username, cancellationToken);

        var description = string.IsNullOrWhiteSpace(request?.Description)
            ? null
            : request.Description.Trim();
        var imageUrl = string.IsNullOrWhiteSpace(request?.ImageUrl)
            ? null
            : request.ImageUrl.Trim();

        var result = await _masseurs.UpdateOneAsync(
            x => x.Id == masseur.Id,
            Builders<Masseur>.Update
                .Set(x => x.UserId, userId)
                .Set(x => x.Description, description)
                .Set(x => x.ImageUrl, imageUrl)
                .Set(x => x.UpdatedAt, DateTime.UtcNow),
            cancellationToken: cancellationToken);

        return result.MatchedCount > 0
            ? ServiceResult.Success()
            : ServiceResult.NotFound("Nem sikerult frissiteni a masszor profilt.");
    }

    public async Task<ServiceResult> UpdateCurrentMassageTypesAsync(string userId, string? email, string? username, UpdateMasseurMassageTypesRequest? request, CancellationToken cancellationToken)
    {
        var masseur = await EnsureProfileAsync(userId, email, username, cancellationToken);
        var requestedIds = (request?.MassageTypeIds ?? [])
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct()
            .ToList();

        var validIds = (await _massageTypes
            .Find(x => x.Id != null && requestedIds.Contains(x.Id) && x.Active)
            .Project(x => x.Id)
            .ToListAsync(cancellationToken))
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .ToList();

        var result = await _masseurs.UpdateOneAsync(
            x => x.Id == masseur.Id,
            Builders<Masseur>.Update
                .Set(x => x.UserId, userId)
                .Set(x => x.MassageTypeIds, validIds)
                .Set(x => x.UpdatedAt, DateTime.UtcNow),
            cancellationToken: cancellationToken);

        return result.MatchedCount > 0
            ? ServiceResult.Success()
            : ServiceResult.NotFound("Nem sikerult frissiteni a vallalt masszazstipusokat.");
    }

    private async Task<Masseur> EnsureProfileAsync(string userId, string? email, string? username, CancellationToken cancellationToken)
    {
        var normalizedEmail = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        var profileFilter = normalizedEmail is null
            ? Builders<Masseur>.Filter.Eq(x => x.UserId, userId)
            : Builders<Masseur>.Filter.Or(
                Builders<Masseur>.Filter.Eq(x => x.UserId, userId),
                Builders<Masseur>.Filter.Eq(x => x.Email, normalizedEmail));

        var masseur = await _masseurs.Find(profileFilter).FirstOrDefaultAsync(cancellationToken);

        if (masseur is not null)
        {
            masseur.MassageTypeIds ??= [];

            if (masseur.UserId != userId && masseur.Id is not null)
            {
                await _masseurs.UpdateOneAsync(
                    x => x.Id == masseur.Id,
                    Builders<Masseur>.Update
                        .Set(x => x.UserId, userId)
                        .Set(x => x.UpdatedAt, DateTime.UtcNow),
                    cancellationToken: cancellationToken);

                masseur.UserId = userId;
            }

            return masseur;
        }

        var userFilter = normalizedEmail is null
            ? Builders<User>.Filter.Eq(x => x.Id, userId)
            : Builders<User>.Filter.Or(
                Builders<User>.Filter.Eq(x => x.Id, userId),
                Builders<User>.Filter.Eq(x => x.Email, normalizedEmail));
        var user = await _users.Find(userFilter).FirstOrDefaultAsync(cancellationToken);

        var displayName = user?.Username ?? username ?? normalizedEmail?.Split('@')[0] ?? "Masszor";
        var nameParts = displayName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var now = DateTime.UtcNow;
        var created = new Masseur
        {
            UserId = user?.Id ?? userId,
            FirstName = nameParts.FirstOrDefault() ?? "Masszor",
            LastName = nameParts.Length > 1 ? string.Join(' ', nameParts.Skip(1)) : string.Empty,
            Email = user?.Email ?? normalizedEmail ?? $"{userId}@local.test",
            Phone = string.Empty,
            MassageTypeIds = [],
            Active = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _masseurs.InsertOneAsync(created, cancellationToken: cancellationToken);
        return created;
    }
}
