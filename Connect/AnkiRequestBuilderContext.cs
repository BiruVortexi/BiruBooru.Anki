namespace BiruBooru.Anki;

public record AnkiRequestBuilderContext
{
    public Type ReturnType { get; init; } = null!;
    
    public string? ConverterParameter { get; init; }
}