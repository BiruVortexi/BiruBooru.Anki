using System.Text.Json;
using System.Text.Json.Serialization;

namespace BiruBooru.Anki;

internal class JsonAnkiNoteConverter : JsonConverter<AnkiNote>
{
    private const string NoteId = "noteId";

    private const string DeckName = "deckName";
    
    private const string ModelName = "modelName";

    private const string Tags = "tags";
    
    private const string Fields = "fields";
    
    private const string LastModified = "mod";
    
    private const int FieldsCount = 5;

    private static readonly JsonAnkiFieldsSetConverter FieldsConverter = new();
        
    public override AnkiNote? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        reader.Read();
        if (reader.TokenType == JsonTokenType.EndObject) return null;
        
        var note = new AnkiNote();
        var setFieldsCount = 0;
        var noteSet = false;
        do
        {
            if (reader.TokenType == JsonTokenType.EndObject) break;

            if (noteSet || reader.TokenType != JsonTokenType.PropertyName)
            {
                reader.Skip();
                continue;
            }
            
            switch (reader.GetString())
            {
                case NoteId:
                    SetNoteId(ref reader, note);
                    noteSet = UpdateSetFieldsCount(ref setFieldsCount);
                    break;
                
                case Tags:
                    SetTags(ref reader, note);
                    noteSet = UpdateSetFieldsCount(ref setFieldsCount);
                    break;
                
                case Fields:
                    SetFields(ref reader, note);
                    noteSet = UpdateSetFieldsCount(ref setFieldsCount);
                    break;
                
                case ModelName:
                    SetModelName(ref reader, note);
                    noteSet = UpdateSetFieldsCount(ref setFieldsCount);
                    break;
                
                case LastModified:
                    SetLastModified(ref reader, note);
                    noteSet = UpdateSetFieldsCount(ref setFieldsCount);
                    break;
                
                default:
                    reader.Skip();
                    break;
            }
        } while (reader.Read());

        note.LastModified = note.LastModified == default ? DateTimeOffset.FromUnixTimeMilliseconds(note.Id).UtcDateTime : note.LastModified;
        return note;
    }
    
    private static bool UpdateSetFieldsCount(ref int setFieldsCount) =>
        ++setFieldsCount == FieldsCount;
    
    private static void SetNoteId(ref Utf8JsonReader reader, AnkiNote ankiNote)
    {
        reader.Read();
        ankiNote.Id = reader.GetInt64();
    }
    
    private static void SetModelName(ref Utf8JsonReader reader, AnkiNote ankiNote)
    {
        reader.Read();
        ankiNote.ModelName = reader.GetString()!;
    }
    
    private static void SetFields(ref Utf8JsonReader reader, AnkiNote ankiNote)
    {
        reader.Read();
        ankiNote.Fields = FieldsConverter.Read(ref reader, null!, null!)!;
    }
    
    private static void SetTags(ref Utf8JsonReader reader, AnkiNote ankiNote)
    {
        var tags = new List<string>();
        reader.Read();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndArray) break;
            tags.Add(reader.GetString()!);
        }

        ankiNote.Tags = tags;
    }
    
    private static void SetLastModified(ref Utf8JsonReader reader, AnkiNote ankiNote)
    {
        reader.Read();
        var value = reader.GetInt64();
        ankiNote.LastModified = DateTimeOffset.FromUnixTimeSeconds(value).UtcDateTime;
        ankiNote.LastModified = DateTimeOffset.FromUnixTimeSeconds(value).UtcDateTime;
    }
    
    public override void Write(Utf8JsonWriter writer, AnkiNote value, JsonSerializerOptions options)
    {
        throw new NotImplementedException();
    }
}