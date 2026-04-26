using System.Text.Json;
using System.Text.Json.Serialization;

namespace BiruBooru.Anki;

internal class JsonAnkiCardConverter : JsonConverter<AnkiCard>
{
    private const string CardId = "cardId";
    
    private const string NoteId = "note";

    private const string Fields = "fields";
    
    private const string Status = "queue";

    private const string LastModified = "mod";

    private const int FieldsCount = 5;
    
    private static readonly JsonAnkiFieldConverter FieldConverter = new();
    
    public override AnkiCard? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        reader.Read();
        if (reader.TokenType == JsonTokenType.EndObject) return null;
        
        var card = new AnkiCard();
        var setFieldsCount = 0;
        var cardSet = false;
        do
        {
            if (reader.TokenType == JsonTokenType.EndObject) break;

            if (cardSet || reader.TokenType != JsonTokenType.PropertyName)
            {
                reader.Skip();
                continue;
            }
            
            switch (reader.GetString())
            {
                case CardId:
                    SetCardId(ref reader, card);
                    cardSet = UpdateSetFieldsCount(ref setFieldsCount);
                    break;
                
                case NoteId:
                    SetNoteId(ref reader, card);
                    cardSet = UpdateSetFieldsCount(ref setFieldsCount);
                    break;
                
                case Fields:
                    SetFields(ref reader, card);
                    cardSet = UpdateSetFieldsCount(ref setFieldsCount);
                    break;
                
                case Status:
                    SetStatus(ref reader, card);
                    cardSet = UpdateSetFieldsCount(ref setFieldsCount);
                    break;
                
                case LastModified:
                    SetLastModified(ref reader, card);
                    cardSet = UpdateSetFieldsCount(ref setFieldsCount);
                    break;
                
                default:
                    reader.Skip();
                    break;
            }
        } while (reader.Read());

        card.LastModified = card.LastModified == default ? DateTimeOffset.FromUnixTimeMilliseconds(card.Id).UtcDateTime : card.LastModified;
        return card;
    }

    private static bool UpdateSetFieldsCount(ref int setFieldsCount) =>
        ++setFieldsCount == FieldsCount;
    
    private static void SetCardId(ref Utf8JsonReader reader, AnkiCard ankiCard)
    {
        reader.Read();
        ankiCard.Id = reader.GetInt64();
    }
    
    private static void SetFields(ref Utf8JsonReader reader, AnkiCard ankiCard)
    {
        reader.Read();
        reader.Read();
        ankiCard.Front = FieldConverter.Read(ref reader, typeof(AnkiField), null!)!;
        reader.Read();
        ankiCard.Back = FieldConverter.Read(ref reader, typeof(AnkiField), null!)!;
        reader.Read();
    }

    private static void SetNoteId(ref Utf8JsonReader reader, AnkiCard ankiCard)
    {
        reader.Read();
        ankiCard.NoteId = reader.GetInt64();
    }

    private static void SetStatus(ref Utf8JsonReader reader, AnkiCard ankiCard)
    {
        reader.Read();
        ankiCard.Status = (AnkiCardStatus)reader.GetInt32();
    }

    private static void SetLastModified(ref Utf8JsonReader reader, AnkiCard ankiCard)
    {
        reader.Read();
        var value = reader.GetInt64();
        ankiCard.LastModified = DateTimeOffset.FromUnixTimeSeconds(value).UtcDateTime;
    }
    
    public override void Write(Utf8JsonWriter writer, AnkiCard value, JsonSerializerOptions options)
    {
        throw new NotImplementedException();
    }
}