using System.Text.Json.Serialization;

namespace BiruBooru.Anki;

public class AnkiField
{
    private string _value = string.Empty;
    
    public string Name { get; }
    
    public string Value { get => _value; set => _value = value ?? string.Empty; }

    internal AnkiField(string name, string? value = null)
    {
        Name = name ?? string.Empty;
        Value = value!;
    }
}