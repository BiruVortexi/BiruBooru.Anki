using System.Text.Json.Serialization;

namespace BiruBooru.Anki;

internal interface IJsonParametrizedConverter
{
    object? Parameter { get; set; }
}