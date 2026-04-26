namespace BiruBooru.Anki;

public class AnkiNoteSynchronizer(AnkiClient client) : AnkiEntitySynchronizer<AnkiNote>
{
    protected override async Task<DateTime> GetModTimeAsync(long id, CancellationToken cancellationToken) => (await GetModTimesAsync([id], cancellationToken)).First();

    protected override Task<DateTime[]> GetModTimesAsync(IEnumerable<long> ids, CancellationToken cancellationToken) => client.NotesModTimeAsync(ids, cancellationToken);

    protected override async Task<AnkiNote?> GetInfoAsync(long id, CancellationToken cancellationToken) => (await GetInfosAsync([id], cancellationToken)).First();
    
    protected override Task<AnkiNote?[]> GetInfosAsync(IEnumerable<long> ids, CancellationToken cancellationToken) => client.NotesInfoAsync(ids, cancellationToken);
    
    protected override Task<long[]> FindIdsAsync(Action<AnkiQueryBuilder> queryBuilder, CancellationToken cancellationToken) => client.FindNotesAsync(queryBuilder, cancellationToken);
    
    protected override void Refresh(AnkiNote note, AnkiNote newNote)
    {
        note.Fields = newNote.Fields;
        note.Tags = newNote.Tags;
        note.ModelName = newNote.ModelName;
        note.LastModified = newNote.LastModified;
    }
}