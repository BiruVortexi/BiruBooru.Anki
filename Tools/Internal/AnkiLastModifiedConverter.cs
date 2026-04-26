using System.Text.Json;
using System.Text.Json.Serialization;

namespace BiruBooru.Anki;

internal class AnkiLastModifiedConverter : JsonConverter<DateTime>
{
    private const string Mod = "mod";
    
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        DateTime lastModified = default;
        var lastModifiedSet = false;
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject) break;
            
            if (lastModifiedSet || reader.TokenType != JsonTokenType.PropertyName || reader.GetString() != Mod)
            {
                reader.Skip();
                continue;
            }
            
            reader.Read();
            var value = reader.GetInt64();
            lastModified = value == 0 ? DateTime.MinValue : DateTimeOffset.FromUnixTimeSeconds(value).LocalDateTime; 
            lastModifiedSet = true;
        }

        return lastModified;
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        throw new NotImplementedException();
    }
}