namespace BiruBooru.Anki;

public record AnkiModelTemplate
{
    internal AnkiModelTemplate()
    {
    }
    
    public string Front { get; init; } = string.Empty;
    
    public string Back { get; init; } = string.Empty;
}