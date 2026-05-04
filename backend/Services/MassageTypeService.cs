using MassageProject.Api.Data;
using MassageProject.Api.Models;
using MongoDB.Driver;

namespace MassageProject.Api.Services;

public sealed class MassageTypeService : IMassageTypeService
{
    private readonly IMongoRepository<MassageType> _repository;
    private readonly IMongoCollection<MassageType> _massageTypes;
    private readonly IMongoCollection<Masseur> _masseurs;

    public MassageTypeService(IMongoRepository<MassageType> repository, IMongoDatabase database)
    {
        _repository = repository;
        _massageTypes = database.GetCollection<MassageType>("massagetypes");
        _masseurs = database.GetCollection<Masseur>("masseur");
    }

    public async Task<IReadOnlyCollection<MassageType>> ListPublicAsync(CancellationToken cancellationToken)
    {
        return await _massageTypes
            .Find(x => x.Active)
            .SortBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<MassageType>> ListAllAsync(CancellationToken cancellationToken)
    {
        return await _massageTypes
            .Find(Builders<MassageType>.Filter.Empty)
            .SortBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<MassageType>> ListForMasseurAsync(string masseurId, CancellationToken cancellationToken)
    {
        var masseur = await _masseurs.Find(x => x.UserId == masseurId).FirstOrDefaultAsync(cancellationToken);
        var typeIds = masseur?.MassageTypeIds ?? [];
        if (typeIds.Count == 0)
        {
            return [];
        }

        return await _massageTypes
            .Find(x => x.Id != null && typeIds.Contains(x.Id) && x.Active)
            .SortBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<MassageType>> CreateAsync(MassageType entity, CancellationToken cancellationToken)
    {
        entity.MasseurId = string.Empty;
        var created = await _repository.CreateAsync(entity, cancellationToken);
        return ServiceResult<MassageType>.Success(created);
    }

    public async Task<ServiceResult> UpdateAsync(string id, MassageType entity, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return ServiceResult.NotFound();
        }

        entity.MasseurId = string.Empty;
        var updated = await _repository.UpdateAsync(id, entity, cancellationToken);
        return updated ? ServiceResult.Success() : ServiceResult.NotFound();
    }

    public async Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return ServiceResult.NotFound();
        }

        var deleted = await _repository.DeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            return ServiceResult.NotFound();
        }

        await _masseurs.UpdateManyAsync(
            Builders<Masseur>.Filter.AnyEq(x => x.MassageTypeIds, id),
            Builders<Masseur>.Update.Pull(x => x.MassageTypeIds, id),
            cancellationToken: cancellationToken);

        return ServiceResult.Success();
    }
}
