using MassageProject.Api.Contracts.Admin;
using MassageProject.Api.Data;
using MassageProject.Api.Models;
using MassageProject.Api.Security;
using MongoDB.Driver;

namespace MassageProject.Api.Services;

public sealed class AdminMasseurService : IAdminMasseurService
{
    private readonly IMongoRepository<Masseur> _repository;
    private readonly IMongoCollection<Masseur> _masseurs;
    private readonly IMongoCollection<User> _users;
    private readonly IPasswordHasher _passwordHasher;

    public AdminMasseurService(IMongoRepository<Masseur> repository, IMongoDatabase database, IPasswordHasher passwordHasher)
    {
        _repository = repository;
        _masseurs = database.GetCollection<Masseur>("masseur");
        _users = database.GetCollection<User>("users");
        _passwordHasher = passwordHasher;
    }

    public async Task<ServiceResult<Masseur>> CreateAsync(AdminMasseurRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var existingUser = await _users.Find(x => x.Email == email).FirstOrDefaultAsync(cancellationToken);
        if (existingUser is not null)
        {
            return ServiceResult<Masseur>.Conflict("Ezzel az email cimmel mar letezik felhasznalo.");
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            Username = $"{request.FirstName.Trim()} {request.LastName.Trim()}".Trim(),
            Email = email,
            PasswordHash = _passwordHasher.Hash(string.IsNullOrWhiteSpace(request.Password) ? "Masseur123!" : request.Password),
            Role = "masseur",
            CreatedAt = now,
            UpdatedAt = now
        };

        await _users.InsertOneAsync(user, cancellationToken: cancellationToken);

        var masseur = ToMasseur(request, email);
        masseur.UserId = user.Id;
        var created = await _repository.CreateAsync(masseur, cancellationToken);
        return ServiceResult<Masseur>.Success(created);
    }

    public async Task<ServiceResult> UpdateAsync(string id, AdminMasseurRequest request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return ServiceResult.NotFound();
        }

        var email = NormalizeEmail(request.Email);
        var user = !string.IsNullOrWhiteSpace(existing.UserId)
            ? await _users.Find(x => x.Id == existing.UserId).FirstOrDefaultAsync(cancellationToken)
            : await _users.Find(x => x.Email == existing.Email).FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            var now = DateTime.UtcNow;
            user = new User
            {
                Username = $"{request.FirstName.Trim()} {request.LastName.Trim()}".Trim(),
                Email = email,
                PasswordHash = _passwordHasher.Hash(string.IsNullOrWhiteSpace(request.Password) ? "Masseur123!" : request.Password),
                Role = "masseur",
                CreatedAt = now,
                UpdatedAt = now
            };
            await _users.InsertOneAsync(user, cancellationToken: cancellationToken);
        }
        else
        {
            var update = Builders<User>.Update
                .Set(x => x.Username, $"{request.FirstName.Trim()} {request.LastName.Trim()}".Trim())
                .Set(x => x.Email, email)
                .Set(x => x.Role, "masseur")
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                update = update.Set(x => x.PasswordHash, _passwordHasher.Hash(request.Password));
            }

            await _users.UpdateOneAsync(x => x.Id == user.Id, update, cancellationToken: cancellationToken);
        }

        var masseur = ToMasseur(request, email);
        masseur.UserId = user.Id;
        masseur.MassageTypeIds = existing.MassageTypeIds ?? [];
        var updated = await _repository.UpdateAsync(id, masseur, cancellationToken);
        return updated ? ServiceResult.Success() : ServiceResult.NotFound();
    }

    public async Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return ServiceResult.NotFound();
        }

        if (!string.IsNullOrWhiteSpace(existing.UserId))
        {
            await _users.DeleteOneAsync(x => x.Id == existing.UserId, cancellationToken);
        }

        var deleted = await _repository.DeleteAsync(id, cancellationToken);
        return deleted ? ServiceResult.Success() : ServiceResult.NotFound();
    }

    private static Masseur ToMasseur(AdminMasseurRequest request, string email)
    {
        return new Masseur
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            Phone = request.Phone.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim(),
            Active = request.Active
        };
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
