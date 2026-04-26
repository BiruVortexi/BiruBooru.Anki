namespace BiruBooru.Anki;

public static class AnkiExtensions
{
    private static string _defaultFront = "Front";
    
    private static string _defaultBack = "Back";
    
    public static (string fieldName, string value) Front(this string front) => (_defaultFront, front);
    
    public static (string fieldName, string value) Back(this string back) => (_defaultFront, back);
    
    public static void SetDefaultFront(string front) => _defaultFront = front;
    
    public static void SetDefaultBack(string back) => _defaultBack = back;
    
    public static string GetFront(this AnkiCard card) => card.Front.Value;
    
    public static void SetFront(this AnkiCard card, string value) => card.Front.Value = value;
    
    public static string GetBack(this AnkiCard card) => card.Back.Value;
    
    public static void SetBack(this AnkiCard card, string value) => card.Back.Value = value;

    public static string Get(this AnkiNote note, string name) => note.Fields[name];
    
    public static string Set(this AnkiNote note, string name, string value) => note.Fields[name] = value;
    
    public static bool TryGet(this AnkiNote note, string name, out string? value) => note.Fields.TryGetValue(name, out value);
    
    public static bool TrySet(this AnkiNote note, string name, string value) => note.Fields.TrySetValue(name, value);

    public static AnkiNote CreateNote(this AnkiModel model) => model.CreateNote(((string fieldName, string value)[])[]);
    
    public static AnkiNote CreateNote(this AnkiModel model, params (string fieldName, string value)[] values) =>
        model.CreateNote([], values);
    
    public static AnkiNote CreateNote(this AnkiModel model, IEnumerable<string> tags, params (string fieldName, string value)[] values)
    {
        if (model.Fields.Length < values.Length)
            throw new ArgumentException($"Too many values: expected at most {model.Fields.Length}, got {values.Length}.");

        var note = new AnkiNote(model) { Tags = tags.ToList() };
        foreach (var (fieldName, value) in values) 
            if (!note.TrySet(fieldName, value))
                throw new ArgumentException($"Field '{fieldName}' not found in model '{model.Name}'");
        
        return note;
    }
    
    internal static IEnumerable<AnkiCard> MapNew(this AnkiNote note, AnkiModel model, long[] cardIds) =>
        model.Templates.Select((t, i) => note.Map(t).FinalizeNew(cardIds[i]));

    public static bool IsValid(this AnkiNote note, AnkiModel model) =>
        new HashSet<string>(note.Fields.GetNames()).SetEquals(new HashSet<string>(model.Fields));
    
    public static void CheckValid(this AnkiNote note, AnkiModel model)
    {
        if (!note.IsValid(model))
            throw new ArgumentException("The note fields are invalid");
    }

    private static AnkiCard Map(this AnkiNote note, AnkiModelTemplate template) =>
        note.GetMappedCard(template, note.Get(template.Front), note.Get(template.Back));

    private static AnkiCard GetMappedCard(this AnkiNote note, AnkiModelTemplate template, string front, string back) =>
        new() { NoteId = note.Id, Front = new (template.Front, front), Back = new (template.Back, back) };

    private static AnkiCard FinalizeNew(this AnkiCard card, long cardId)
    {
        card.Id = cardId;
        card.Status = AnkiCardStatus.New;
        card.LastModified = DateTimeOffset.FromUnixTimeMilliseconds(cardId).UtcDateTime;

        return card;
    }
}