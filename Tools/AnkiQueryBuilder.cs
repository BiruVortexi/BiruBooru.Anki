using BiruBooru.Anki;

public sealed class AnkiQueryBuilder
{
    private const string CidPrefix = "cid:";
    private const string NidPrefix = "nid:";
    private const string DeckPrefix = "deck:";
    private const string TagPrefix = "tag:";
    private const string NotePrefix = "note:";
    private const string IsPrefix = "is:";
    private const string FlagPrefix = "flag:";
    private const string AddedPrefix = "added:";
    private const string EditedPrefix = "edited:";
    private const string RatedPrefix = "rated:";
    private const string RegexPrefix = "re:";
    private const string WordPrefix = "w:";
    private const string IgnoreCasePrefix = "nc:";
    
    private const string IsDueValue = "due";
    private const string IsNewValue = "new";
    private const string IsLearnValue = "learn";
    private const string IsReviewValue = "review";
    private const string IsBuriedValue = "buried";
    private const string IsSuspendedValue = "suspended";
    
    private const string OrOperator = " or ";
    private const string OpenParen = "(";
    private const string CloseParen = ")";
    private const string NotPrefix = "-";

    private readonly List<string> _parts = [];
    
    private bool _pendingOr;

    public AnkiQueryBuilder Text(string text) => AddPart(EscapeText(text));

    public AnkiQueryBuilder CardId(long id) => AddPart($"{CidPrefix}{id}");
    
    public AnkiQueryBuilder NoteId(long id) => AddPart($"{NidPrefix}{id}");
    
    public AnkiQueryBuilder Deck(string name) => AddPart($"{DeckPrefix}{Escape(name)}");
    
    public AnkiQueryBuilder Tag(string tag) => AddPart($"{TagPrefix}{tag}");
    
    public AnkiQueryBuilder Model(string modelName) => AddPart($"{NotePrefix}{Escape(modelName)}");
    
    public AnkiQueryBuilder Field(string fieldName, string value) => AddPart($"{Escape(fieldName)}:{Escape(value)}");

    public AnkiQueryBuilder Field(AnkiField field) => Field(field.Name, field.Value);

    public AnkiQueryBuilder Is(AnkiCardStatus status)
    {
        return status switch
        {
            AnkiCardStatus.Buried => IsBuried(),
            AnkiCardStatus.Suspended => IsSuspended(),
            AnkiCardStatus.New => IsNew(),
            AnkiCardStatus.Learn => IsLearn(),
            AnkiCardStatus.Relearn => IsLearn(),
            AnkiCardStatus.Review => IsReview(),
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
    }

    public AnkiQueryBuilder IsDue() => AddPart($"{IsPrefix}{IsDueValue}");
    public AnkiQueryBuilder IsNew() => AddPart($"{IsPrefix}{IsNewValue}");
    public AnkiQueryBuilder IsLearn() => AddPart($"{IsPrefix}{IsLearnValue}");
    
    public AnkiQueryBuilder IsReview() => AddPart($"{IsPrefix}{IsReviewValue}");
    public AnkiQueryBuilder IsBuried() => AddPart($"{IsPrefix}{IsBuriedValue}");
    public AnkiQueryBuilder IsSuspended() => AddPart($"{IsPrefix}{IsSuspendedValue}");

    public AnkiQueryBuilder Flag(int flag) => AddPart($"{FlagPrefix}{flag}");
    
    public AnkiQueryBuilder Added(int days) => AddPart($"{AddedPrefix}{days}");
    
    public AnkiQueryBuilder Edited(int days) => AddPart($"{EditedPrefix}{days}");
    
    public AnkiQueryBuilder Rated(int days) => AddPart($"{RatedPrefix}{days}");
    
    public AnkiQueryBuilder Regex(string regex) => AddPart($"{RegexPrefix}{regex}");
    
    public AnkiQueryBuilder Word(string text) => AddPart($"{WordPrefix}{EscapeText(text)}");
    
    public AnkiQueryBuilder IgnoreCase(string text) => AddPart($"{IgnoreCasePrefix}{EscapeText(text)}");

    public AnkiQueryBuilder Or()
    {
        _pendingOr = true;
        return this;
    }

    public AnkiQueryBuilder Group(Action<AnkiQueryBuilder> groupBuilder)
    {
        var innerBuilder = new AnkiQueryBuilder();
        groupBuilder(innerBuilder);
        AddPart($"{OpenParen}{innerBuilder}{CloseParen}");
        return this;
    }

    public AnkiQueryBuilder Not(Action<AnkiQueryBuilder> notBuilder)
    {
        var innerBuilder = new AnkiQueryBuilder();
        notBuilder(innerBuilder);
        AddPart($"{NotPrefix}{OpenParen}{innerBuilder}{CloseParen}");
        return this;
    }

    private AnkiQueryBuilder AddPart(string part)
    {
        if (_pendingOr && _parts.Count > 0)
        {
            _parts[^1] = $"{_parts[^1]}{OrOperator}{part}";
            _pendingOr = false;
        }
        else
            _parts.Add(part);
        return this;
    }

    private static string EscapeText(string text) =>
        ContainsSpecialChars(text) ? $"\"{text.Replace("\\", @"\\").Replace("\"", "\\\"")}\"" : text;

    private static bool ContainsSpecialChars(string text) => text.Any(ch => ch is ' ' or '"' or '*' or '_' or '\\');

    private static string Escape(string value) => value.Contains(' ') ? $"\"{value}\"" : value;

    public string Build() => string.Join(" ", _parts);
}