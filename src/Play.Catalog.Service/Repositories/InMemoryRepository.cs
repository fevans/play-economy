// Repositories/InMemRepository.cs
using System.Collections.Concurrent;
using System.Reflection;

namespace Play.Catalog.Service.Repositories;

public class InMemRepository<T> : IRepository<T> where T : class
{
    private readonly ConcurrentDictionary<Guid, T> _data = new();
    private static readonly PropertyInfo IdProperty = typeof(T).GetProperty("Id")!;

    public Task<IReadOnlyCollection<T>> GetAllAsync(CancellationToken ct = default)
        => Task.FromResult((IReadOnlyCollection<T>)_data.Values.ToList());

    public Task<T?> GetAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(_data.GetValueOrDefault(id));

    public Task CreateAsync(T entity, CancellationToken ct = default)
    {
        var id = (Guid)IdProperty.GetValue(entity)!;
        _data[id] = entity;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(T entity, CancellationToken ct = default)
    {
        var id = (Guid)IdProperty.GetValue(entity)!;
        _data[id] = entity;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _data.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}