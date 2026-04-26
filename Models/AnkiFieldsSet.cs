using System.Collections;
using System.Text.Json.Serialization;

namespace BiruBooru.Anki;

[JsonConverter(typeof(JsonAnkiFieldsSetConverter))]
public class AnkiFieldsSet(IEnumerable<AnkiField> fields) : IEnumerable<AnkiField>
{
    private readonly List<AnkiField> _fields = fields.ToList();

    public AnkiField this[int i] => _fields[i];

    public string this[string name]
    {
        get => _fields.First(field => field.Name == name).Value;
        set { _fields.First(field => field.Name == name).Value = value; }
    }
    
    public AnkiFieldsSet(params (string Name, string Value)[] fields)
        : this(fields.Select(f => new AnkiField(f.Name, f.Value)))
    {
    }
    
    public AnkiFieldsSet(params string[] fields)
        : this(fields.Select(f => new AnkiField(f)))
    {
    }

    public bool TryGetValue(string name, out string? value)
    {
        var result = TryGetField(name, out var field);
        value = field?.Value;
        return result;
    }

    public bool TryGetField(string name, out AnkiField? field)
    {
        field = null;
        var index = _fields.FindIndex(f => f.Name == name);
        if (index < 0)
            return false;
        
        field = _fields[index];
        return true;
    }

    public bool TrySetValue(string name, string value)
    {
        var index = _fields.FindIndex(f => f.Name == name);
        if (index < 0)
            return false;
        
        _fields[index].Value = value;
        return true;
    }

    public string[] GetNames()
        => _fields.Select(field => field.Name).ToArray();

    public IEnumerator<AnkiField> GetEnumerator()
        => _fields.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => 
        GetEnumerator();
}