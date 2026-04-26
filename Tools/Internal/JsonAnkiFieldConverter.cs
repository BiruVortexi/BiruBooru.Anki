using System.Text.Json;
using System.Text.Json.Serialization;

namespace BiruBooru.Anki;

public class JsonAnkiFieldConverter : JsonConverter<AnkiField>
{
    private static readonly string DefaultBreak = Environment.NewLine;

    private const string AnkiBreak = "<br>";

    private const string Value = "value";
    
    public override AnkiField? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var field = new AnkiField(reader.GetString()!);
        var fieldSet = false;
        reader.Read();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject) break;
            
            if (fieldSet || reader.TokenType != JsonTokenType.PropertyName || reader.GetString() != Value)
            {
                reader.Skip();
                continue;
            }
            
            reader.Read();
            field.Value = FromAnkiString(reader.GetString()!);
            fieldSet = true;
        }
        
        return field;
    }

    public override void Write(Utf8JsonWriter writer, AnkiField value, JsonSerializerOptions options) => 
        writer.WriteString(value.Name, ToAnkiString(value.Value));
    
    private static string ToAnkiString(string text) =>
        text.Replace(DefaultBreak, AnkiBreak);
    
    private static string FromAnkiString(string text) =>
        text.Replace(AnkiBreak, DefaultBreak);
}