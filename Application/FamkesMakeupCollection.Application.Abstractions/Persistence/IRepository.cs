using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Persistence;

public interface IRepository<TAggregate, TKey> where TAggregate : IAggregate<TKey>
{
    /// <summary>The aggregate with this key, whoever it belongs to. Empty when there is none.</summary>
    Task<TAggregate?> GetAsync(TKey key, CancellationToken ct = default);

    /// <summary>Stores the aggregate as it is now, also when it is new.</summary>
    Task SaveAsync(TAggregate aggregate, CancellationToken ct = default);

    /// <summary>Deletes the aggregate with everything in it; does nothing when it is already gone.</summary>
    Task DeleteAsync(TAggregate aggregate, CancellationToken ct = default);
}
