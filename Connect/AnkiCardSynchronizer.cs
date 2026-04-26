namespace BiruBooru.Anki;

public class AnkiCardSynchronizer(AnkiClient client) : AnkiEntitySynchronizer<AnkiCard>
{
    protected override async Task<DateTime> GetModTimeAsync(long id, CancellationToken cancellationToken) => (await client.CardsModTimeAsync([id], cancellationToken)).First();

    protected override Task<DateTime[]> GetModTimesAsync(IEnumerable<long> ids, CancellationToken cancellationToken) => client.CardsModTimeAsync(ids, cancellationToken);

    protected override async Task<AnkiCard?> GetInfoAsync(long id, CancellationToken cancellationToken) => (await GetInfosAsync([id], cancellationToken)).First();
    
    protected override Task<AnkiCard?[]> GetInfosAsync(IEnumerable<long> ids, CancellationToken cancellationToken) => client.CardsInfoAsync(ids, cancellationToken);
    
    protected override Task<long[]> FindIdsAsync(Action<AnkiQueryBuilder> queryBuilder, CancellationToken cancellationToken) => client.FindCardsAsync(queryBuilder, cancellationToken);
    
    protected override void Refresh(AnkiCard card, AnkiCard newCard)
    {
        card.Front = newCard!.Front;
        card.Back = newCard.Back;
        card.Status = newCard.Status;
        card.LastModified = newCard.LastModified;
    }
}