using System.Text.Json;
using System.Text.Json.Serialization;

namespace BiruBooru.Anki;

internal class JsonAnkiFieldsSetConverter : JsonConverter<AnkiFieldsSet>
{
    private static readonly JsonAnkiFieldConverter FieldConverter = new();
    
    public override AnkiFieldsSet? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var fields = new List<AnkiField>();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject) break;
            
            fields.Add(FieldConverter.Read(ref reader, null!, null!)!);
        }
        
        return new AnkiFieldsSet(fields);
    }

    public override void Write(Utf8JsonWriter writer, AnkiFieldsSet value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        foreach (var field in value)
            FieldConverter.Write(writer, field, null!);
        writer.WriteEndObject();
    }
}