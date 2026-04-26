namespace BiruBooru.Anki;

public class AnkiRequestBuilder
{
    private static class Actions
    {
        public const string Version = "version";

        public const string Multi = "multi";
        
        public const string GetProfiles = "getProfiles";

        public const string DeckNames = "deckNames";

        public const string DeckNamesAndIds = "deckNamesAndIds";

        public const string GetDecks = "getDecks";

        public const string CreateDeck = "createDeck";
        
        public const string ChangeDeck = "changeDeck";

        public const string ModelNames = "modelNames";
        
        public const string ModelFieldNames = "modelFieldNames";
        
        public const string ModelFieldsOnTemplates = "modelFieldsOnTemplates";

        public const string CreateModel = "createModel";
        
        public const string DeleteDecks = "deleteDecks";

        public const string AddNote = "addNote";

        public const string AddNotes = "addNotes";

        public const string UpdateNote = "updateNote";
        
        public const string NotesModTime = "notesModTime";

        public const string FindNotes = "findNotes";

        public const string NotesInfo = "notesInfo";

        public const string DeleteNotes = "deleteNotes";

        public const string SuspendCards = "suspend";

        public const string UnsuspendCards = "unsuspend";

        public const string AreSuspended = "areSuspended";

        public const string AreDue = "areDue";
        
        public const string CardsModTime = "cardsModTime";

        public const string FindCards = "findCards";

        public const string CardsInfo = "cardsInfo";

        public const string CardsToNotes = "cardsToNotes";

        public const string ForgetCards = "forgetCards";

        public const string RelearnCards = "relearnCards";

        public const string AnswerCards = "answerCards";

        public const string GetTags = "getTags";

        public const string GetNoteTags = "getNoteTags";

        public const string AddTags = "addTags";

        public const string ReplaceTags = "replaceTags";

        public const string ReplaceTagsInAllNotes = "replaceTagsInAllNotes";

        public const string RemoveTags = "removeTags";

        public const string ClearUnusedTags = "clearUnusedTags";
    }
    
    private const int ApiVersion = 6;
    
    private readonly List<object> _queue = [];

    private readonly List<AnkiRequestBuilderContext> _context = [];

    public AnkiRequestBuilderContext[] Context => [.._context];

    private AnkiRequestBuilder Add<T>(string action, string? converterParameter = null) =>
        Add<T>(new { action, version = ApiVersion }, converterParameter);

    private AnkiRequestBuilder Add<T>(string action, object @params, string? converterParamerer = null) =>
        Add<T>(ParametrizedRequest(action, @params), converterParamerer);

    private AnkiRequestBuilder Add<T>(object request, string? converterParamerer)
    {
        _context.Add(new AnkiRequestBuilderContext { ReturnType = typeof(T), ConverterParameter = converterParamerer} );
        _queue.Add(request);
        return this;
    }

    // Базовые методы
    public AnkiRequestBuilder Version() => Add<int>(Actions.Version);
    
    public AnkiRequestBuilder GetProfiles() => Add<string[]>(Actions.GetProfiles);
    
    // Колоды
    public AnkiRequestBuilder DeckNames() => Add<string[]>(Actions.DeckNames);
    
    public AnkiRequestBuilder DeckNamesAndIds() => Add<Dictionary<string, long>>(Actions.DeckNamesAndIds);
    
    public AnkiRequestBuilder GetDecks(IEnumerable<long> cardIds) => Add<Dictionary<string, List<long>>>(Actions.GetDecks, Cards(cardIds));

    public AnkiRequestBuilder CreateDeck(string deckName) => Add<object>(Actions.CreateDeck, new { deck = deckName });
    
    public AnkiRequestBuilder ChangeDeck(string deckName, IEnumerable<long> cardIds) => Add<object>(Actions.ChangeDeck, new { deck = deckName, cards = cardIds });
    
    public AnkiRequestBuilder DeleteDecks(IEnumerable<string> deckNames, bool cardsToo = false) => Add<object>(Actions.DeleteDecks, new { decks = deckNames, cardsToo });
    
    // Модели
    public AnkiRequestBuilder ModelNames() => Add<string[]>(Actions.ModelNames);
    
    public AnkiRequestBuilder ModelFieldNames(string modelName) => Add<string[]>(Actions.ModelFieldNames, new { modelName });

    public AnkiRequestBuilder ModelFieldsOnTemplates(string modelName) =>
        Add<AnkiModel?>(Actions.ModelFieldsOnTemplates, new { modelName }, modelName);

    internal AnkiRequestBuilder CreateBasicModel() => Add<object>(Actions.CreateModel, BasicModel());

    // Заметки
    public AnkiRequestBuilder AddNote(string deckName, AnkiNote note) 
        => Add<long>(Actions.AddNote, new { note = NoteForAdd(deckName, note) }, deckName);

    public AnkiRequestBuilder AddNotes(string deckName, IEnumerable<AnkiNote> notes) 
        => Add<long[]>(Actions.AddNotes, new { notes = notes.Select(n => NoteForAdd(deckName, n)) }, deckName);
    
    public AnkiRequestBuilder UpdateNote(AnkiNote note) => Add<object>(Actions.UpdateNote, NotesForUpdate(note));
    
    public AnkiRequestBuilder NotesModTime(IEnumerable<long> noteIds) => Add<DateTime[]>(Actions.NotesModTime, Notes(noteIds));
    
    public AnkiRequestBuilder FindNotes(Action<AnkiQueryBuilder> queryBuilder) => Add<long[]>(Actions.FindNotes, Query(queryBuilder));
    
    public AnkiRequestBuilder NotesInfo(IEnumerable<long> noteIds) => Add<AnkiNote?[]>(Actions.NotesInfo, Notes(noteIds));
    
    public AnkiRequestBuilder DeleteNotes(IEnumerable<long> noteIds) => Add<object>(Actions.DeleteNotes, new { notes = noteIds });
    
    // Карточки
    public AnkiRequestBuilder SuspendCards(IEnumerable<long> cardIds) => Add<object>(Actions.SuspendCards, Cards(cardIds));
    
    public AnkiRequestBuilder UnsuspendCards(IEnumerable<long> cardIds) => Add<object>(Actions.UnsuspendCards, Cards(cardIds));
    
    public AnkiRequestBuilder AreSuspended(IEnumerable<long> cardIds) => Add<bool?[]>(Actions.AreSuspended, Cards(cardIds));
    
    public AnkiRequestBuilder AreDue(IEnumerable<long> cardIds) => Add<bool?[]>(Actions.AreDue, Cards(cardIds));
    
    public AnkiRequestBuilder CardsModTime(IEnumerable<long> cardIds) => Add<DateTime[]>(Actions.CardsModTime, Cards(cardIds));
    
    public AnkiRequestBuilder FindCards(Action<AnkiQueryBuilder> queryBuilder) => Add<long[]>(Actions.FindCards, Query(queryBuilder));
    
    public AnkiRequestBuilder CardsInfo(IEnumerable<long> cardIds) => Add<AnkiCard?[]>(Actions.CardsInfo, Cards(cardIds));
    
    public AnkiRequestBuilder CardsToNotes(IEnumerable<long> cardIds) => Add<long[]>(Actions.CardsToNotes, Cards(cardIds));
    
    public AnkiRequestBuilder ForgetCards(IEnumerable<long> cardIds) => Add<object>(Actions.ForgetCards, Cards(cardIds));
    
    public AnkiRequestBuilder RelearnCards(IEnumerable<long> cardIds) => Add<object>(Actions.RelearnCards, Cards(cardIds));

    public AnkiRequestBuilder AnswerCards(IEnumerable<(long CardId, AnkiCardAnswer Answer)> answers) => 
        Add<bool?[]>(Actions.AnswerCards, new { answers = answers.Select(a => new { cardId = a.CardId, ease = (int)a.Answer }) });
    
    // Теги
    public AnkiRequestBuilder AddTags(IEnumerable<long> noteIds, IEnumerable<string> tags) => Add<object>(Actions.AddTags, new { notes = noteIds, tags });
    
    public AnkiRequestBuilder GetTags() => Add<string[]>(Actions.GetTags);
    
    public AnkiRequestBuilder GetNoteTags(long noteId) => Add<string[]>(Actions.GetNoteTags, new { note = noteId });
    
    public AnkiRequestBuilder ReplaceTags(IEnumerable<long> noteIds, string tagToReplace, string replaceWith) =>
        Add<object>(Actions.ReplaceTags, new { notes = noteIds, tag_to_replace = tagToReplace, replace_with_tag = replaceWith });
    
    public AnkiRequestBuilder ReplaceTagsInAllNotes(string tagToReplace, string replaceWith) =>
        Add<object>(Actions.ReplaceTagsInAllNotes, new { tag_to_replace = tagToReplace, replace_with_tag = replaceWith });
    
    public AnkiRequestBuilder RemoveTags(IEnumerable<long> noteIds, IEnumerable<string> tags) =>
        Add<object>(Actions.RemoveTags, new { notes = noteIds, tags });
    
    public AnkiRequestBuilder ClearUnusedTags() => Add<object>(Actions.ClearUnusedTags);

    public AnkiRequestBuilder Foreach<T>(IEnumerable<T> items, Func<T, AnkiRequestBuilder> requestBuilder)
    {
        foreach (var item in items)
            requestBuilder(item);

        return this;
    }
    
    private static object Notes(IEnumerable<long> noteIds) => new { notes = noteIds };
    
    private static object Cards(IEnumerable<long> cardIds) => new { cards = cardIds };

    private static object BasicModel()
    {
        return new
        {
            modelName = "Basic",
            inOrderFields = new List<string> { "Front", "Back" },
            cardTemplates = new List<object>
            {
                new
                {
                    Name = "Card",
                    Front = "{{Front}}",
                    Back = "{{Back}}",
                }
            }
        };
    }
    
    private static object NoteForAdd(string deckName, AnkiNote note)
    {
        return new
        {
            deckName,
            modelName = note.ModelName,
            fields = note.Fields,
            tags = note.Tags,
        };
    }
    
    private static object NotesForUpdate(AnkiNote ankiNote) =>
        new { note = new { id = ankiNote.Id, fields = ankiNote.Fields, tags = ankiNote.Tags } };
    
    private static object Query(Action<AnkiQueryBuilder> queryBuilder)
    {
        var builder = new AnkiQueryBuilder();
        queryBuilder(builder);

        return new { query = builder.Build() };
    }
    
    private static object ParametrizedRequest(string action, object @params) => 
        new { action, version = ApiVersion, @params };

    public object Build() =>
        _queue.Count == 0 ? throw new InvalidOperationException("No actions have been added to the builder.")
            : _queue.Count > 1 ? ParametrizedRequest(Actions.Multi, new { actions = _queue.ToArray() }) : _queue[0];
    public object BuildAndClear()
    {
        var result = Build();
        Clear();
        return result;
    }
    
    public AnkiRequestBuilder Clear()
    {
        _context.Clear();
        _queue.Clear();
        return this;
    }
}