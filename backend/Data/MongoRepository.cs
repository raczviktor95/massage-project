using System.Reflection;
using MongoDB.Driver;

namespace MassageProject.Api.Data;

public sealed class MongoRepository<T> : IMongoRepository<T> where T : MongoDocument, new()
{
    private readonly IMongoCollection<T> _collection;

    public MongoRepository(IMongoDatabase database)
    {
        var attribute = typeof(T).GetCustomAttribute<BsonCollectionAttribute>()
            ?? throw new InvalidOperationException($"Missing {nameof(BsonCollectionAttribute)} on {typeof(T).Name}.");

        _collection = database.GetCollection<T>(attribute.Name);
    }

    public async Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _collection.Find(Builders<T>.Filter.Empty).ToListAsync(cancellationToken);

    public async Task<T?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await _collection.Find(x => x.Id == id).FirstOrDefaultAsync(cancellationToken);

    public async Task<T> CreateAsync(T entity, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        entity.CreatedAt = now;
        entity.UpdatedAt = now;

        await _collection.InsertOneAsync(entity, cancellationToken: cancellationToken);
        return entity;
    }

    public async Task<bool> UpdateAsync(string id, T entity, CancellationToken cancellationToken = default)
    {
        var existing = await GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return false;
        }

        entity.Id = id;
        entity.CreatedAt = existing.CreatedAt;
        entity.UpdatedAt = DateTime.UtcNow;

        var result = await _collection.ReplaceOneAsync(x => x.Id == id, entity, cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var result = await _collection.DeleteOneAsync(x => x.Id == id, cancellationToken);
        return result.DeletedCount > 0;
    }
}
