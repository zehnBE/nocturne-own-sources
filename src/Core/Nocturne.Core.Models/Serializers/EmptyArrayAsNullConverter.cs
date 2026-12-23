using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nocturne.Core.Models.Serializers;

/// <summary>
/// Reads a JSON array where an object is expected as <c>null</c>. The Nightscout data-connector and
/// some legacy Mongo exports serialize an empty map as <c>[]</c>, so AAPS device-status objects can
/// arrive with <c>uploader: []</c> or nested <c>pump.battery: []</c>. Without this, System.Text.Json
/// throws on the array-to-object mismatch, which on the migration path fails the whole
/// <c>DeviceStatus[]</c> page deserialize and aborts the entire devicestatus collection. Mirrors
/// <see cref="Nocturne.Core.Models.OpenApsIobDataConverter"/>, which already tolerates the
/// array-or-object shape for <c>openaps.iob</c>. Applied at the property level, so the nested
/// <see cref="JsonSerializer.Deserialize{T}(string, JsonSerializerOptions)"/> does not re-enter it.
/// </summary>
public sealed class EmptyArrayAsNullConverter<T> : JsonConverter<T?>
    where T : class
{
    public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        if (reader.TokenType == JsonTokenType.StartArray)
        {
            reader.Skip();
            return null;
        }

        using var doc = JsonDocument.ParseValue(ref reader);
        return JsonSerializer.Deserialize<T>(doc.RootElement.GetRawText(), options);
    }

    public override void Write(Utf8JsonWriter writer, T? value, JsonSerializerOptions options)
    {
        if (value == null)
            writer.WriteNullValue();
        else
            JsonSerializer.Serialize(writer, value, options);
    }
}
