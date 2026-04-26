using System.Text.Json.Serialization;

namespace BiruBooru.Anki;

public class AnkiNote : AnkiEntity
{
    public string ModelName { get; internal set; }

    public AnkiFieldsSet Fields { get; internal set; }
    
    public List<string> Tags { get; internal set; } = [];

    internal AnkiNote()
    {
    }

    public AnkiNote(string modelName, AnkiFieldsSet fields)
    {
        ModelName = modelName;
        Fields = fields;
    }

    public AnkiNote(AnkiModel model) : this(model.Name, new AnkiFieldsSet(model.Fields))
    {
    }
}