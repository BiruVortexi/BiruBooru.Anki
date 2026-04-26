using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using BiruBooru.Anki;

namespace BiruBooru.Anki;

public class AnkiClient(string url = AnkiClient.DefaultUrl)
{
    private delegate T ResultReader<out T>(ref Utf8JsonReader reader, AnkiRequestBuilderContext[] context, List<string> errors, CancellationToken cancellationToken);
    
    private delegate T ResultGetter<out T>(byte[] response, AnkiRequestBuilderContext[] context, CancellationToken cancellationToken);
    
    private static readonly HttpClient HttpClient;

    private const string DefaultUrl = "http://127.0.0.1:8765";

    private const string ApplicationJson = "application/json";

    private const string Result = "result";

    private const int Batch = 500;
    
    private static readonly JsonSerializerOptions SerializerOptions;

    static AnkiClient()
    {
        SerializerOptions = new()
        {
            Converters =
            {
                new JsonAnkiModelConverter(),
                new JsonAnkiNoteConverter(),
                new JsonAnkiCardConverter(), 
                new AnkiLastModifiedConverter()
            }
        };
        
        var handler = new SocketsHttpHandler()
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1),
            ConnectTimeout = TimeSpan.FromSeconds(30),
            EnableMultipleHttp2Connections = true,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
        };
        
        HttpClient = new(handler);
        HttpClient.DefaultRequestHeaders.ExpectContinue = false;
        HttpClient.DefaultRequestHeaders.ConnectionClose = false;
        HttpClient.DefaultRequestHeaders.UserAgent.Clear();
    }

    private Task<T> SendRequestAsync<T>(Action<AnkiRequestBuilder> requestBuilder, CancellationToken cancellationToken)
    {
        var builder = new AnkiRequestBuilder();
        requestBuilder(builder);
        return SendRequestAsyncCore(builder, GetSingleResult<T>, cancellationToken)!;
    }

    private async Task<object[]> SendMultiRequestAsync(Action<AnkiRequestBuilder> requestBuilder, CancellationToken cancellationToken)
    {
        var builder = new AnkiRequestBuilder();
        requestBuilder(builder);
        return (builder.Context.Length > 1 ? await SendRequestAsyncCore(builder, GetMultiResult<object>, cancellationToken)
            : [await SendRequestAsyncCore(builder, GetSingleResult<object>, cancellationToken)])! ;
    }

    private Task<T?> SendRequestAsyncCore<T>(AnkiRequestBuilder builder, ResultGetter<T> getResult, CancellationToken cancellationToken)
    {
        var context = builder.Context;
        return SendRequestAsync(JsonSerializer.SerializeToUtf8Bytes(builder.BuildAndClear(), SerializerOptions), context, getResult, cancellationToken);
    }
    
    protected virtual async Task<byte[]> SendRequestAsync(byte[] request, CancellationToken cancellationToken)
    {
        using var httpContent = new ByteArrayContent(request);
        httpContent.Headers.ContentType = new MediaTypeHeaderValue(ApplicationJson);
        
        var response = await HttpClient.PostAsync(url, httpContent, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }
    
    private async Task<T?> SendRequestAsync<T>(byte[] request, AnkiRequestBuilderContext[] context, ResultGetter<T> getResult, CancellationToken cancellationToken) => 
        getResult(await SendRequestAsync(request, cancellationToken), context, cancellationToken);

    private static T? GetSingleResult<T>(byte[] response, AnkiRequestBuilderContext[] context, CancellationToken cancellationToken) =>
        GetResult(response, ReadSingleResult<T>, context, cancellationToken);
    
    private static T?[] GetMultiResult<T>(byte[] response, AnkiRequestBuilderContext[] context, CancellationToken cancellationToken) =>
        GetResult(response, ReadMultiResult<T>, context, cancellationToken);
    
    private static T GetResult<T>(byte[] response, ResultReader<T> resultReader, AnkiRequestBuilderContext[] context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reader = new Utf8JsonReader(response);
        cancellationToken.ThrowIfCancellationRequested();
        var result = GetResult(ref reader, resultReader, context, cancellationToken, out var errors);
        var error = string.Join(Environment.NewLine, errors);
        return error.Length > 0 ? throw new AnkiException(error) : result;
    }

    private static T? ReadSingleResult<T>(ref Utf8JsonReader reader, AnkiRequestBuilderContext[] context, List<string> errors, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        
        if (SerializerOptions.GetConverter(context[0].ReturnType) is IJsonParametrizedConverter converter)
            converter.Parameter = context[0].ConverterParameter;
        
        return reader.TokenType != JsonTokenType.Null ? (T?)JsonSerializer.Deserialize(ref reader, context[0].ReturnType, SerializerOptions) : default;
    }

    private static T?[] ReadMultiResult<T>(ref Utf8JsonReader reader, AnkiRequestBuilderContext[] context, List<string> errors, CancellationToken cancellationToken)
    {
        var result = new List<T?>();
        var index = 0;
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndArray) break;

            if (reader.TokenType == JsonTokenType.PropertyName) continue;
            
            result.Add(GetResult(ref reader, ReadSingleResult<T>, [context[index++]], cancellationToken, out var singleResultErrors));
            cancellationToken.ThrowIfCancellationRequested();
            errors.AddRange(singleResultErrors);
        }

        return result.ToArray();
    }
    
    private static T GetResult<T>(ref Utf8JsonReader reader, ResultReader<T> readResult, AnkiRequestBuilderContext[] context, CancellationToken cancellationToken, out List<string> errors)
    {
        errors = [];
        T? result = default;
        
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject) break;
            
            if (reader.TokenType != JsonTokenType.PropertyName) continue;
            
            var propertyName = reader.GetString();
            reader.Read();
            if (propertyName == Result)
                result = readResult(ref reader, context, errors, cancellationToken);
            
            else
            {
                var error = reader.GetString();
                if (error != null)
                    errors.Add(error);
            }
        }

        return result!;
    }

// Базовые методы
public Task<int> VersionAsync(CancellationToken cancellationToken = default) => 
    SendRequestAsync<int>(b => b.Version(), cancellationToken);

public Task<object[]> MultiAsync(Action<AnkiRequestBuilder> requestBuilder, CancellationToken cancellationToken = default) =>
    SendMultiRequestAsync(CheckNull(requestBuilder), cancellationToken);

public Task<string[]> GetProfilesAsync(CancellationToken cancellationToken = default) => 
    SendRequestAsync<string[]>(b => b.GetProfiles(), cancellationToken);

// Колоды
public Task<string[]> DeckNamesAsync(CancellationToken cancellationToken = default) => 
    SendRequestAsync<string[]>(b => b.DeckNames(), cancellationToken);

public Task<Dictionary<string, long>> DeckNamesAndIdsAsync(CancellationToken cancellationToken = default) =>
    SendRequestAsync<Dictionary<string, long>>(b => b.DeckNamesAndIds(), cancellationToken);

public Task<Dictionary<string, List<long>>> GetDecksAsync(IEnumerable<long> cardIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<Dictionary<string, List<long>>>(b => b.GetDecks(CheckNull(cardIds)), cancellationToken);

public Task CreateDeckAsync(string deckName, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.CreateDeck(CheckEmpty(deckName)), cancellationToken);

public Task ChangeDeckAsync(string deckName, IEnumerable<long> cardIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.ChangeDeck(CheckEmpty(deckName), CheckNull(cardIds)), cancellationToken);

public Task DeleteDecksAsync(IEnumerable<string> deckNames, bool cardsToo = false, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.DeleteDecks(CheckNull(deckNames), cardsToo), cancellationToken);

// Модели
public Task<string[]> ModelNamesAsync(CancellationToken cancellationToken = default) =>
    SendRequestAsync<string[]>(b => b.ModelNames(), cancellationToken);

public Task<string[]> ModelFieldNamesAsync(string modelName, CancellationToken cancellationToken = default) =>
    SendRequestAsync<string[]>(b => b.ModelFieldNames(CheckEmpty(modelName)), cancellationToken);

public Task<AnkiModel?> ModelFieldsOnTemplatesAsync(string modelName, CancellationToken cancellationToken = default) =>
    SendRequestAsync<AnkiModel?>(b => b.ModelFieldsOnTemplates(CheckEmpty(modelName)), cancellationToken);

internal Task CreateBasicModelAsync(CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.CreateBasicModel(), cancellationToken);

// Заметки
public Task<long> AddNoteAsync(string deckName, AnkiNote note, CancellationToken cancellationToken = default) =>
    SendRequestAsync<long>(b => b.AddNote(CheckEmpty(deckName), CheckNull(note)), cancellationToken);

public Task<long[]> AddNotesAsync(string deckName, IEnumerable<AnkiNote> notes, CancellationToken cancellationToken = default) =>
    SendRequestAsync<long[]>(b => b.AddNotes(CheckEmpty(deckName), CheckNull(notes)), cancellationToken);

public Task UpdateNoteAsync(AnkiNote ankiNote, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.UpdateNote(CheckNull(ankiNote)), cancellationToken);

public Task<DateTime[]> NotesModTimeAsync(IEnumerable<long> noteIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<DateTime[]>(b => b.NotesModTime(CheckNull(noteIds)), cancellationToken);

public Task<long[]> FindNotesAsync(Action<AnkiQueryBuilder> queryBuilder, CancellationToken cancellationToken = default) =>
    SendRequestAsync<long[]>(b => b.FindNotes(CheckNull(queryBuilder)), cancellationToken);

public Task<AnkiNote?[]> NotesInfoAsync(IEnumerable<long> noteIds, CancellationToken cancellationToken = default) =>
    AnkiInfoAsync(CheckNull(noteIds), GetNotesInfo, cancellationToken);

public Task DeleteNotesAsync(IEnumerable<long> noteIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.DeleteNotes(CheckNull(noteIds)), cancellationToken);

// Карточки
public Task SuspendCardsAsync(IEnumerable<long> cardIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.SuspendCards(CheckNull(cardIds)), cancellationToken);

public Task UnsuspendCardsAsync(IEnumerable<long> cardIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.UnsuspendCards(CheckNull(cardIds)), cancellationToken);

public Task<bool?[]> AreSuspendedAsync(IEnumerable<long> cardIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<bool?[]>(b => b.AreSuspended(CheckNull(cardIds)), cancellationToken);

public Task<bool?[]> AreDueAsync(IEnumerable<long> cardIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<bool?[]>(b => b.AreDue(CheckNull(cardIds)), cancellationToken);

public Task<DateTime[]> CardsModTimeAsync(IEnumerable<long> cardIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<DateTime[]>(b => b.CardsModTime(CheckNull(cardIds)), cancellationToken);

public Task<long[]> FindCardsAsync(Action<AnkiQueryBuilder> queryBuilder, CancellationToken cancellationToken = default) =>
    SendRequestAsync<long[]>(b => b.FindCards(CheckNull(queryBuilder)), cancellationToken);

public Task<AnkiCard?[]> CardsInfoAsync(IEnumerable<long> cardIds, CancellationToken cancellationToken = default) =>
    AnkiInfoAsync(CheckNull(cardIds), GetCardsInfo, cancellationToken);

public Task<long[]> CardsToNotesAsync(IEnumerable<long> cardIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<long[]>(b => b.CardsToNotes(CheckNull(cardIds)), cancellationToken);

public Task ForgetCardsAsync(IEnumerable<long> cardIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.ForgetCards(CheckNull(cardIds)), cancellationToken);

public Task RelearnCardsAsync(IEnumerable<long> cardIds, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.RelearnCards(CheckNull(cardIds)), cancellationToken);

public Task<bool?[]> AnswerCardsAsync(IEnumerable<(long CardId, AnkiCardAnswer Answer)> answers, CancellationToken cancellationToken = default) =>
    SendRequestAsync<bool?[]>(b => b.AnswerCards(CheckNull(answers)), cancellationToken);

// Теги
public Task AddTagsAsync(IEnumerable<long> noteIds, IEnumerable<string> tags, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.AddTags(CheckNull(noteIds), CheckNull(tags)), cancellationToken);

public Task<string[]> GetTagsAsync(CancellationToken cancellationToken = default) =>
    SendRequestAsync<string[]>(b => b.GetTags(), cancellationToken);

public Task<string[]> GetNoteTagsAsync(long noteId, CancellationToken cancellationToken = default) =>
    SendRequestAsync<string[]>(b => b.GetNoteTags(CheckNegative(noteId)), cancellationToken);

public Task ReplaceTagsAsync(IEnumerable<long> noteIds, string tagToReplace, string replaceWith, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.ReplaceTags(CheckNull(noteIds), CheckEmpty(tagToReplace), CheckEmpty(replaceWith)), cancellationToken);

public Task ReplaceTagsInAllNotesAsync(string tagToReplace, string replaceWith, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.ReplaceTagsInAllNotes(CheckEmpty(tagToReplace), CheckEmpty(replaceWith)), cancellationToken);

public Task RemoveTagsAsync(IEnumerable<long> noteIds, IEnumerable<string> tags, CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.RemoveTags(CheckNull(noteIds), CheckNull(tags)), cancellationToken);

public Task ClearUnusedTagsAsync(CancellationToken cancellationToken = default) =>
    SendRequestAsync<object>(b => b.ClearUnusedTags(), cancellationToken);

    private static async Task<TEntity?[]> AnkiInfoAsync<TEntity>(IEnumerable<long> ankiIds, Func<IEnumerable<long>, CancellationToken, Task<TEntity?[]>> getEntitiesInfo, CancellationToken cancellationToken)
        where  TEntity : AnkiEntity
    {
        var ids = ankiIds.ToList();
        var entities = new TEntity?[ids.Count];

        for (var i = 0; i < ids.Count; i += Batch)
        {
            var result = await getEntitiesInfo(ids.Skip(i).Take(Batch), cancellationToken)!;
            for (var j = 0; j < result.Length; j++)
                entities[i + j] = result[j];
        }

        return entities;
    }

    private Task<AnkiNote?[]> GetNotesInfo(IEnumerable<long> noteIds, CancellationToken cancellationToken) =>
        SendRequestAsync<AnkiNote?[]>(b => b.NotesInfo(noteIds), cancellationToken);
    
    private Task<AnkiCard?[]> GetCardsInfo(IEnumerable<long> cardIds, CancellationToken cancellationToken) =>
        SendRequestAsync<AnkiCard?[]>(b => b.CardsInfo(cardIds), cancellationToken);
    
    private static T CheckNull<T>(T value, [CallerArgumentExpression(nameof(value))] string paramName = null!) =>
        value ?? throw new ArgumentNullException(paramName);

    private static long CheckNegative(long value, [CallerArgumentExpression(nameof(value))] string paramName = null!) =>
        value < 0 ? throw new ArgumentOutOfRangeException(paramName, "Id must be positive.") : value;
    
    private static string CheckEmpty(string value, [CallerArgumentExpression(nameof(value))] string paramName = null!) => 
        string.IsNullOrWhiteSpace(value)  ? throw new ArgumentException($"'{paramName}' cannot be null, empty, or consist only of white-space characters.", paramName) : value;
}