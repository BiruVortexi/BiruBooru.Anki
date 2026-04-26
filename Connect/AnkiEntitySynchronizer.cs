using System.Collections.ObjectModel;

namespace BiruBooru.Anki;

public abstract class AnkiEntitySynchronizer<T> where T: AnkiEntity
{
    public Task RefreshAsync(T entity, CancellationToken cancellationToken = default) => 
        RefreshEntityAsync(entity, cancellationToken);

    public Task RefreshAsync(IList<T> entities, CancellationToken cancellationToken = default) =>
        RefreshCollectionAsync(entities, cancellationToken);

    public Task RefreshByQueryAsync(IList<T> entities, Action<AnkiQueryBuilder> queryBuilder, CancellationToken cancellationToken = default) =>
        RefreshCollectionByQueryAsync(entities, queryBuilder, cancellationToken);
    
    private async Task RefreshEntityAsync(T entity, CancellationToken cancellationToken)
    {
        var modTime = await GetModTimeAsync(entity.Id, cancellationToken);
        if (modTime <= entity.LastModified) return;
        
        var newEntity = await GetInfoAsync(entity.Id, cancellationToken);
        Refresh(entity, newEntity!);
    }
    
    private async Task RefreshCollectionAsync(IList<T> entities, CancellationToken cancellationToken)
    {
        var entitiesToUpdate = await GetOutdatedEntitiesAsync(entities, true, cancellationToken);
        if (entitiesToUpdate.Count == 0) return;
        
        var entitiesInfo = await GetInfosAsync(entitiesToUpdate.Select(e => e.Id), cancellationToken);
        for (var i = 0; i < entitiesToUpdate.Count; i++)
            Refresh(entitiesToUpdate[i], entitiesInfo[i]!);
    }
    
    private async Task RefreshCollectionByQueryAsync(IList<T> entities, Action<AnkiQueryBuilder> queryBuilder, CancellationToken cancellationToken)
    {
        var deckIds = await FindIdsAsync(queryBuilder, cancellationToken);
        var deckIdSet = new HashSet<long>(deckIds);
        var localIdSet = new HashSet<long>(entities.Select(e => e.Id));
        
        var entitiesToRemove = localIdSet.Except(deckIdSet).ToList();
        for (var i = entities.Count - 1; i >= 0; i--)
            if (entitiesToRemove.Contains(entities[i].Id)) entities.RemoveAt(i);

        var entitiestoUpdate = await GetOutdatedEntitiesAsync(entities, false, cancellationToken);
        
        var entitiesToAdd = deckIdSet.Except(localIdSet).ToList();
        var newEntitiesInfo = await GetInfosAsync(entitiestoUpdate.Select(e => e.Id).Concat(entitiesToAdd), cancellationToken);
        for (var i = 0; i < entitiestoUpdate.Count; i++)
            Refresh(entitiestoUpdate[i], newEntitiesInfo[i]!);
        
        for (var i = entitiestoUpdate.Count; i < newEntitiesInfo.Length; i++)
            entities.Add(newEntitiesInfo[i]!);
    }
    
    private async Task<List<T>> GetOutdatedEntitiesAsync(IList<T> entities, bool removeZeroModTime, CancellationToken cancellationToken)
    {
        if (entities.Count == 0)
            return [];

        var modTimes = await GetModTimesAsync(entities.Select(e => e.Id), cancellationToken);
        var outdated = new List<T>();

        for (var i = entities.Count - 1; i >= 0; i--)
        {
            var entity = entities[i];
            var modTime = modTimes[i];
            if (!removeZeroModTime && modTime == DateTime.MinValue)
                entities.RemoveAt(i);
            
            else if (modTime > entity.LastModified) 
                outdated.Add(entity);
        }
        
        return outdated;
    }
    
    protected abstract Task<DateTime> GetModTimeAsync(long id, CancellationToken cancellationToken);
    
    protected abstract Task<DateTime[]> GetModTimesAsync(IEnumerable<long> ids, CancellationToken cancellationToken);
    
    protected abstract Task<T?> GetInfoAsync(long id, CancellationToken cancellationToken);
    
    protected abstract Task<T?[]> GetInfosAsync(IEnumerable<long> ids, CancellationToken cancellationToken);
    
    protected abstract Task<long[]> FindIdsAsync(Action<AnkiQueryBuilder> queryBuilder, CancellationToken cancellationToken);
    
    protected abstract void Refresh(T target, T source);
}