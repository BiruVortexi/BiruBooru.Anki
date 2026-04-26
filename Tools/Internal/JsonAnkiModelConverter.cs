using System.Text.Json;
using System.Text.Json.Serialization;

namespace BiruBooru.Anki;

public class JsonAnkiModelConverter : JsonConverter<AnkiModel>, IJsonParametrizedConverter
{
    public object? Parameter { get; set; }

    public override AnkiModel? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var fields = new List<string>();
        var templates = new List<AnkiModelTemplate>();

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject) break;
            
            if (reader.TokenType != JsonTokenType.PropertyName) continue;
            
            reader.Read();
            var front = ReadSide(ref reader);
            var back = ReadSide(ref reader);
            
            if (!fields.Contains(front))
                fields.Add(front);
            
            if (!fields.Contains(back))
                fields.Add(back);
            
            templates.Add(new AnkiModelTemplate() { Front = front, Back = back } );
        }

        return new AnkiModel(Parameter?.ToString() ?? string.Empty, fields.ToArray(), templates.ToArray());
    }

    private string ReadSide(ref Utf8JsonReader reader)
    {
        var strings = new List<string>();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndArray) break;

            if (reader.TokenType == JsonTokenType.String)
                strings.Add(reader.GetString()!);
        }

        return string.Join(", ", strings.ToArray());
    }

    public override void Write(Utf8JsonWriter writer, AnkiModel value, JsonSerializerOptions options)
    {
        throw new NotImplementedException();
    }
}