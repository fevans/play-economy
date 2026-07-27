// Repositories/MongoRepository.cs
using MongoDB.Driver;

namespace Play.Catalog.Service.Repositories;

public class MongoRepository<T>(IMongoCollection<T> collection) : IRepository<T> where T : class
{
    public async Task<IReadOnlyCollection<T>> GetAllAsync(CancellationToken ct = default)
        => await collection.Find(Builders<T>.Filter.Empty).ToListAsync(ct);

    public async Task<T?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var filter = Builders<T>.Filter.Eq("_id", id);
        return await collection.Find(filter).FirstOrDefaultAsync(ct);
    }

    public Task CreateAsync(T entity, CancellationToken ct = default)
        => collection.InsertOneAsync(entity, cancellationToken: ct);

    public Task UpdateAsync(T entity, CancellationToken ct = default)
    {
        var idProperty = typeof(T).GetProperty("Id")!;
        var id = (Guid)idProperty.GetValue(entity)!;
        var filter = Builders<T>.Filter.Eq("_id", id);
        return collection.ReplaceOneAsync(filter, entity, cancellationToken: ct);
    }

    public Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var filter = Builders<T>.Filter.Eq("_id", id);
        return collection.DeleteOneAsync(filter, ct);
    }
}