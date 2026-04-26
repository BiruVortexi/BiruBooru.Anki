using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace BiruBooru.Anki;

public class AnkiService
{
    private readonly Lazy<AnkiCardSynchronizer> _cardSynchronizer;
    
    private readonly Lazy<AnkiNoteSynchronizer> _noteSynchronizer;

    private Task<ReadOnlyDictionary<string, AnkiModel>> ModelsAsync { get; set; } = null!;

    private Task<AnkiModel> DefaultModelAsync { get; set; } = null!;
    
    private AnkiCardSynchronizer CardSynchronizer => _cardSynchronizer.Value;
    
    private AnkiNoteSynchronizer NoteSynchronizer =>  _noteSynchronizer.Value;
    
    public AnkiClient Client { get; }
    
    public AnkiService(string? url = null)
    {
        Client = url == null ? new AnkiClient() : new AnkiClient(url!);
        _cardSynchronizer = new(() => new(Client));
        _noteSynchronizer = new(() => new(Client));
        UpdateModels();
    }

    public async Task<bool> CanConnectAsync()
    {
        try
        {
            await Client.VersionAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }
    
    public void UpdateModels()
    {
        ModelsAsync = InitializeModelsAsync();
        DefaultModelAsync = InitializeDefaultModelAsync();
    }
    
    public Task<ReadOnlyDictionary<string, AnkiModel>> GetModelsAsync() => ModelsAsync;

    public Task<AnkiModel> GetDefaultModelAsync() => DefaultModelAsync;
    
    public void SetDefaultModel(string modelName) => DefaultModelAsync = GetDefaultModelAsync(modelName);

    public async Task<AnkiNote> CreateNoteAsync(string deckName, AnkiModel model, IEnumerable<string> tags, params (string fieldName, string value)[] values)
    {
        var note = model.CreateNote(tags, values);
        await AddNotesCoreAsync(deckName, [note], false);
        return note;
    }

    public async Task<AnkiNote> CreateNoteAsync(string deckName, IEnumerable<string> tags, params (string fieldName, string value)[] values) =>
        await CreateNoteAsync(deckName, await DefaultModelAsync, tags, values);
    
    public Task<AnkiNote> CreateNoteAsync(string deckName, AnkiModel model, params (string fieldName, string value)[] values) =>
        CreateNoteAsync(deckName, model, [], values);
    
    public async Task<AnkiNote> CreateNoteAsync(string deckName, params (string fieldName, string value)[] values) =>
        await CreateNoteAsync(deckName, await DefaultModelAsync, values);
    
    public async Task CreateNotesAsync(string deckName, params (string fieldName, string value)[] values) =>
        await CreateNoteAsync(deckName, await DefaultModelAsync, values);

    public Task<AnkiNote[]> CreateNotesAsync(string deckName, params (AnkiModel model, IEnumerable<string> tags, (string fieldName, string value)[] values)[] notesParams) =>
        CreateNotesCoreAsync(deckName, notesParams, p => p.model.CreateNote(p.tags, p.values));
    
    public Task<AnkiNote[]> CreateNotesAsync(string deckName, AnkiModel model, params (IEnumerable<string> tags, (string fieldName, string value)[] values)[] notesParams) =>
        CreateNotesCoreAsync(deckName, notesParams, p => model.CreateNote(p.tags, p.values));

    public async Task<AnkiNote[]> CreateNotesAsync(string deckName, params (IEnumerable<string> tags, (string fieldName, string value)[] values)[] notesParams) =>
        await CreateNotesAsync(deckName, await DefaultModelAsync, notesParams);
    
    public Task<AnkiNote[]> CreateNotesAsync(string deckName, params (AnkiModel model, (string fieldName, string value)[] values)[] notesParams) =>
        CreateNotesCoreAsync(deckName, notesParams, p => p.model.CreateNote(p.values));
    
    public Task<AnkiNote[]> CreateNotesAsync(string deckName, AnkiModel model, params (string fieldName, string value)[][] fieldsValues) =>
        CreateNotesCoreAsync(deckName, fieldsValues, model.CreateNote);

    public async Task<AnkiNote[]> CreateNotesAsync(string deckName, params (string fieldName, string value)[][] fieldsValues) =>
        await CreateNotesAsync(deckName, await DefaultModelAsync, fieldsValues);

    private async Task<AnkiNote[]> CreateNotesCoreAsync<T>(string deckName, T[] notesParams, Func<T, AnkiNote> noteFactory)
    {
        var notes = notesParams.Select(noteFactory).ToArray();
        await AddNotesCoreAsync(deckName, notes, false);
        return notes;
    }
    
    public async Task<(AnkiNote Note, AnkiCard[] Cards)> CreateNoteGetCardsAsync(string deckName, AnkiModel model, IEnumerable<string> tags, CancellationToken cancellationToken = default, params (string fieldName, string value)[] values)
    {
        var note = model.CreateNote(tags, values);
        var cards = await AddNotesGetCardsCoreAsync(deckName, [note], false, cancellationToken);
        return (note, cards);
    }

    public async Task<(AnkiNote Note, AnkiCard[] Cards)> CreateNoteGetCardsAsync(string deckName, IEnumerable<string> tags, CancellationToken cancellationToken = default, params (string fieldName, string value)[] values) =>
        await CreateNoteGetCardsAsync(deckName, await DefaultModelAsync,  tags, cancellationToken, values);
    
    public Task<(AnkiNote Note, AnkiCard[] Cards)> CreateNoteGetCardsAsync(string deckName, AnkiModel model, CancellationToken cancellationToken = default, params (string fieldName, string value)[] values) =>
        CreateNoteGetCardsAsync(deckName, model, [], cancellationToken, values);
    
    public async Task<(AnkiNote Note, AnkiCard[] Cards)> CreateNoteGetCardsAsync(string deckName, CancellationToken cancellationToken = default, params (string fieldName, string value)[] values) =>
        await CreateNoteGetCardsAsync(deckName, await DefaultModelAsync, cancellationToken, values);

    public Task<(AnkiNote[] Notes, AnkiCard[] Cards)> CreateNotesGetCardsAsync(string deckName, params (AnkiModel model, IEnumerable<string> tags, (string fieldName, string value)[] values)[] notesParams) =>
        CreateNotesGetCardsCoreAsync(deckName, notesParams, p => p.model.CreateNote(p.tags, p.values));
    
    public Task<(AnkiNote[] Notes, AnkiCard[] Cards)> CreateNotesGetCardsAsync(string deckName, AnkiModel model, params (IEnumerable<string> tags, (string fieldName, string value)[] values)[] notesParams) =>
        CreateNotesGetCardsCoreAsync(deckName, notesParams, p => model.CreateNote(p.tags, p.values));

    public async Task<(AnkiNote[] Notes, AnkiCard[] Cards)> CreateNotesGetCardsAsync(string deckName, params (IEnumerable<string> tags, (string fieldName, string value)[] values)[] notesParams) =>
        await CreateNotesGetCardsAsync(deckName, await DefaultModelAsync, notesParams);
    
    public Task<(AnkiNote[] Notes, AnkiCard[] Cards)> CreateNotesGetCardsAsync(string deckName, params (AnkiModel model, (string fieldName, string value)[] values)[] notesParams) =>
        CreateNotesGetCardsCoreAsync(deckName, notesParams, p => p.model.CreateNote(p.values));
    
    public Task<(AnkiNote[] Notes, AnkiCard[] Cards)> CreateNotesGetCardsAsync(string deckName, AnkiModel model, params (string fieldName, string value)[][] fieldsValues) =>
        CreateNotesGetCardsCoreAsync(deckName, fieldsValues, model.CreateNote);

    public async Task<(AnkiNote[] Notes, AnkiCard[] Cards)> CreateNotesGetCardsAsync(string deckName, params (string fieldName, string value)[][] fieldsValues) =>
        await CreateNotesGetCardsAsync(deckName, await DefaultModelAsync, fieldsValues);
    
    private async Task<(AnkiNote[] Notes, AnkiCard[] Cards)> CreateNotesGetCardsCoreAsync<T>(string deckName, T[] notesParams, Func<T, AnkiNote> noteFactory)
    {
        var notes = notesParams.Select(noteFactory).ToArray();
        var cards = await AddNotesGetCardsCoreAsync(deckName, notes, false);
        return (notes, cards);
    }
    
    public Task AddNoteAsync(string deckName, AnkiNote note) => 
        AddNotesCoreAsync(deckName, [note]);
    
    public Task AddNotesAsync(string deckName, IEnumerable<AnkiNote> notes) =>
        AddNotesCoreAsync(deckName, notes);
    
    public Task AddNotesAsync(string deckName, params AnkiNote[] notes) =>
        AddNotesCoreAsync(deckName, notes);
    
    public Task<AnkiCard[]> AddNoteGetCardsAsync(string deckName, AnkiNote note) => 
        AddNotesGetCardsCoreAsync(deckName, [note]);
    
    public Task<AnkiCard[]> AddNotesGetCardsAsync(string deckName, IEnumerable<AnkiNote> notes) =>
        AddNotesGetCardsCoreAsync(deckName, notes);
        
    public Task<AnkiCard[]> AddNotesGetCardsAsync(string deckName, params AnkiNote[] notes) =>
        AddNotesGetCardsCoreAsync(deckName, notes);
    
    private async Task<long[]> AddNotesCoreAsync(string deckName, IEnumerable<AnkiNote> notes, bool validateNotes = true, CancellationToken cancellationToken = default)
    {
        var notesArray = notes.ToArray();
        if (validateNotes)
            foreach (var note in notesArray)
                await ValidateNoteAsync(note);
        
        var noteIds = await Client.AddNotesAsync(deckName, notesArray, cancellationToken);
        for (var i = 0; i < notesArray.Length; i++)
            FillEntity(notesArray[i], noteIds[i]);
        
        return noteIds;
    }

    private async Task<AnkiCard[]> AddNotesGetCardsCoreAsync(string deckName, IEnumerable<AnkiNote> notes, bool validateNotes = true, CancellationToken cancellationToken = default)
    {
        var notesArray = notes.ToArray();
        var noteIds = await AddNotesCoreAsync(deckName, notesArray, validateNotes, cancellationToken);

        var cardsIds = await Client.MultiAsync(r =>
            r.Foreach(noteIds, n => r.FindCards(q => q.NoteId(n))), cancellationToken);
        
        var cards = new List<AnkiCard>();
        AnkiModel? model = null;
        for (var i = 0; i < notesArray.Length; i++)
        {
            var note = notesArray[i];
            if (model is null || model.Name != note.ModelName) model = (await ModelsAsync)[note.ModelName];
            cards.AddRange(note.MapNew(model, (long[])cardsIds[i]));
        }
        
        return cards.ToArray();
    }

    private static DateTime LastModifiedFromId(long id) =>
        DateTimeOffset.FromUnixTimeMilliseconds(id).UtcDateTime;
    
    public async Task<AnkiNote?[]> GetNotesAsync(Action<AnkiQueryBuilder> queryBuilder)
    {
        var noteIds = await Client.FindNotesAsync(queryBuilder);
        return await Client.NotesInfoAsync(noteIds);
    }

    public async Task UpdateNoteAsync(AnkiNote note, CancellationToken cancellationToken = default)
    {
        await Client.UpdateNoteAsync(note, cancellationToken);
        note.LastModified = DateTime.UtcNow;
    }

    public async Task UpdateNotesAsync(IEnumerable<AnkiNote> notes, CancellationToken cancellationToken = default)
    {
        var notesArray = notes.ToArray();
        await Client.MultiAsync(r => r.Foreach(notesArray, r.UpdateNote), cancellationToken);
        foreach (var note in notesArray) note.LastModified = DateTime.UtcNow;
    }

    public Task RefreshAsync(AnkiNote note, CancellationToken cancellationToken = default) => 
        NoteSynchronizer.RefreshAsync(note, cancellationToken);

    public Task RefreshAsync(List<AnkiNote> notes, CancellationToken cancellationToken = default) =>
        NoteSynchronizer.RefreshAsync(notes, cancellationToken);

    public Task RefreshByQueryAsync(IList<AnkiNote> notes, Action<AnkiQueryBuilder> queryBuilder, CancellationToken cancellationToken = default) =>
        NoteSynchronizer.RefreshByQueryAsync(notes, queryBuilder, cancellationToken);

    public Task DeleteNoteAsync(long id) =>
        Client.DeleteNotesAsync([id]);
    
    public async Task DeleteNoteAsync(AnkiNote note)
    {
        await DeleteNoteAsync(note.Id);
        NullifyNote(note);
    }

    public Task DeleteNotesAsync(IEnumerable<long> noteIds) =>
        Client.DeleteNotesAsync(noteIds);
    
    public async Task DeleteNotesAsync(IEnumerable<AnkiNote> notes)
    {
        var notesArray = notes.ToArray();
        await DeleteNotesAsync(notesArray.Select(n => n.Id));
        foreach (var note in notesArray) NullifyNote(note);
    }
    
    private static void NullifyNote(AnkiNote note)
    {
        note.Id = -1;
        note.LastModified = DateTime.MinValue;
    }

    public async Task<AnkiCard> CreateCardAsync(string deckName, AnkiModel model, string front, string back, CancellationToken cancellationToken = default)
    {
        if (model.Templates.Length > 1)
            throw new ArgumentException("Only one card can be added.");
        
        var result = await CreateNoteGetCardsAsync(deckName, cancellationToken, ("Front", front), ("Back", back));
        return result.Cards[0];
    }

    public async Task<AnkiCard> CreateCardAsync(string deckName, string front, string back, CancellationToken cancellationToken = default) =>
        await CreateCardAsync(deckName, await DefaultModelAsync, front, back, cancellationToken);
    
    public async Task<AnkiCard[]> CreateCardsAsync(string deckName, AnkiModel model, params (string Front, string Back)[] cardsParams)
    {
        if (model.Templates.Length > 1)
            throw new ArgumentException("Only one card can be added.");

        var notesParams = cardsParams.Select<(string Front, string Back), (string Name, string Value)[]>(p =>
            [("Front", p.Front), ("Back", p.Back)]).ToArray();
        
        var result = await CreateNotesGetCardsAsync(deckName, notesParams);
        return result.Cards;
    }

    public async Task<AnkiCard[]> CreateCardsAsync(string deckName, params (string Front, string Back)[] cardsParams) =>
        await CreateCardsAsync(deckName, await DefaultModelAsync, cardsParams);

    public Task<AnkiCard?[]> GetCardsAsync(AnkiNote note) =>
        GetCardsAsync(q => q.NoteId(note.Id));
    
    public async Task<AnkiCard?[]> GetCardsAsync(Action<AnkiQueryBuilder> queryBuilder)
    {
        var noteIds = await Client.FindCardsAsync(queryBuilder);
        return await Client.CardsInfoAsync(noteIds);
    }
    
    public async Task<bool?> AnswerCardAsync(AnkiCard card, AnkiCardAnswer answer, CancellationToken cancellationToken = default) =>
        (await AnswerCardsAsync([(card.Id, answer)], cancellationToken)).First();

    public async Task<bool?[]> AnswerCardsAsync(IEnumerable<(long CardId, AnkiCardAnswer Answer)> answers, CancellationToken cancellationToken = default)
    {
        var answersArray = answers.ToArray();
        var result = await Client.MultiAsync(r => r.RelearnCards(answersArray.Select(a => a.CardId)).AnswerCards(answersArray), cancellationToken);
        return (bool?[])result[1];
    }

    public async Task UpdateCardAsync(AnkiCard card, CancellationToken cancellationToken = default)
    {
        await Client.UpdateNoteAsync(GetCardNote(card), cancellationToken);
        card.LastModified = DateTime.UtcNow;
    }

    public async Task UpdateCardsAsync(IEnumerable<AnkiCard> cards, CancellationToken cancellationToken = default)
    {
        var cardsArray = cards.ToArray();
        await UpdateNotesAsync(cardsArray.Select(GetCardNote), cancellationToken);
        foreach (var card in cardsArray) card.LastModified = DateTime.UtcNow;
    }

    public async Task RelearnCardsAsync(IEnumerable<AnkiCard> cards, CancellationToken cancellationToken = default)
    {
        var cardsArray = cards.ToArray();
        await Client.RelearnCardsAsync(cardsArray.Select(c => c.Id), cancellationToken);
        foreach (var card in cardsArray)
        {
            if (card.Status is AnkiCardStatus.New or AnkiCardStatus.Learn or AnkiCardStatus.Relearn)
                return;
            
            card.Status = AnkiCardStatus.Relearn;
            card.LastModified = DateTime.UtcNow;
        }
    }

    private static AnkiNote GetCardNote(AnkiCard card) => 
        new AnkiNote { Id = card.NoteId, Fields = new AnkiFieldsSet([card.Front, card.Back]) };
    
    public Task RefreshAsync(AnkiCard card, CancellationToken cancellationToken = default) => 
        CardSynchronizer.RefreshAsync(card, cancellationToken);

    public Task RefreshAsync(IList<AnkiCard> cards, CancellationToken cancellationToken = default) =>
        CardSynchronizer.RefreshAsync(cards, cancellationToken);

    public Task RefreshByQueryAsync(IList<AnkiCard> cards, Action<AnkiQueryBuilder> queryBuilder, CancellationToken cancellationToken = default) =>
        CardSynchronizer.RefreshByQueryAsync(cards, queryBuilder, cancellationToken);

    public Task RemoveCardAsync(AnkiCard card, CancellationToken cancellationToken = default) => DeleteCardsAsync([card], cancellationToken);
    
    public Task DeleteCardsAsync(IEnumerable<AnkiCard> cards, CancellationToken cancellationToken = default) =>
        Client.DeleteNotesAsync(cards.Select(c => c.NoteId), cancellationToken);

    private static void FillEntity(AnkiEntity entity, long id)
    {
        entity.Id = id;
        entity.LastModified = LastModifiedFromId(entity.Id);
    }

    private async Task<ReadOnlyDictionary<string, AnkiModel>> InitializeModelsAsync()
    {
        var modelNames = await Client.ModelNamesAsync();
        var multi = await Client.MultiAsync(r => r.Foreach(modelNames, r.ModelFieldsOnTemplates));
        return multi.Cast<AnkiModel>().ToDictionary(model => model.Name).AsReadOnly();
    }

    private async Task<AnkiModel> InitializeDefaultModelAsync()
    {
        const string front = "Front";
        const string back = "Back";
        const string basic = "Basic";
        
        var models = await ModelsAsync;
        var model = models.Values.FirstOrDefault(m => m.Templates.Length == 1 && m.Fields.Contains(front) && m.Fields.Contains(back));
        if (model is not null) return model;
        
        var result = await Client.MultiAsync(r => r.CreateBasicModel().ModelFieldsOnTemplates(basic));
        model = (AnkiModel)result[1];
        return model;
    }

    private async Task<AnkiModel> GetDefaultModelAsync(string modelName) => 
       !(await ModelsAsync).TryGetValue(modelName, out var model) ? throw new ArgumentOutOfRangeException($"Model '{modelName}' not found.") : model;
    
    private async Task ValidateNoteAsync(AnkiNote note) => note.CheckValid(await CheckModelExistsAsync(note.ModelName));

    private async Task<AnkiModel> CheckModelExistsAsync(string modelName) => 
        !(await ModelsAsync).TryGetValue(modelName, out var model) ? throw new ArgumentException("The model does not exist") : model;
    
    private static T CheckNull<T>(T value, [CallerArgumentExpression(nameof(value))] string paramName = null!) =>
        value ?? throw new ArgumentNullException(paramName);

    private static long CheckNegative(long value, [CallerArgumentExpression(nameof(value))] string paramName = null!) =>
        value < 0 ? throw new ArgumentOutOfRangeException(paramName, "Id must be positive.") : value;
    
    private static string CheckEmpty(string value, [CallerArgumentExpression(nameof(value))] string paramName = null!) => 
        string.IsNullOrWhiteSpace(value)  ? throw new ArgumentException($"'{paramName}' cannot be null, empty, or consist only of white-space characters.", paramName) : value;
}