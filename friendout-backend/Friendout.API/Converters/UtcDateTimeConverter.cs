using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace friendout_backend.Converters;

/// <summary>
/// Ensures all DateTime values are serialized with a trailing 'Z' (UTC indicator)
/// so JavaScript clients parse them correctly as UTC rather than local time.
/// </summary>
public class UtcDateTimeConverter : JsonConverter<DateTime>
{
    /// <summary>
    /// Reads a date/time and marks it as UTC. The value itself is not shifted, only its kind
    /// is forced to <see cref="DateTimeKind.Utc"/>.
    /// </summary>
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetDateTime();
        return DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }

    /// <summary>
    /// Writes a date/time as an ISO 8601 string ending with 'Z', treating the value as UTC.
    /// </summary>
    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }
}
