namespace BiruBooru.Anki;

public record AnkiModel
{
    internal AnkiModel()
    {
    }

    public AnkiModel(string name, string[] fields, AnkiModelTemplate[] templates) : this()
    {
        Name = name;
        Fields = fields;
        Templates = templates;
    }

    public string Name { get; init; } = string.Empty;

    public string[] Fields { get; init; } = [];

    public AnkiModelTemplate[] Templates { get; init; } = [];
}