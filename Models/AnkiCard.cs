using System.Text.Json.Serialization;

namespace BiruBooru.Anki;

public class AnkiCard : AnkiEntity
{
    public long NoteId { get; internal set; }

    public AnkiField Front { get; internal set; }

    public AnkiField Back { get; internal set; }
    
    public AnkiCardStatus Status { get; internal set; }
    
    internal AnkiCard()
    {
    }
}