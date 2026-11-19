using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoBro.Plugin.SDK.Models.Metrics;

namespace MoBro.Plugin.SDK.Json;

/// <summary>
/// Converts JSON data to a <see cref="MetricValue"/> object and vice versa.
/// </summary>
public class MetricValueConverter : JsonConverter<MetricValue>
{
  /// <inheritdoc />
  public override MetricValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    if (reader.TokenType != JsonTokenType.StartObject)
    {
      throw new JsonException();
    }

    string? id = null;
    DateTimeOffset? timestamp = null;
    object? value = null;

    while (reader.Read())
    {
      switch (reader.TokenType)
      {
        case JsonTokenType.EndObject:
          if (id == null || timestamp == null)
          {
            throw new JsonException();
          }

          return new MetricValue(id, timestamp.Value, value);

        case JsonTokenType.PropertyName:
        {
          var propertyName = reader.GetString();
          reader.Read();

          switch (propertyName)
          {
            case "Id":
              id = reader.GetString();
              break;
            case "Timestamp":
              timestamp = reader.GetDateTimeOffset();
              break;
            case "Value":
              switch (reader.TokenType)
              {
                case JsonTokenType.False:
                  value = false;
                  break;
                case JsonTokenType.True:
                  value = true;
                  break;
                case JsonTokenType.String:
                  value = reader.GetString();
                  break;
                case JsonTokenType.Number:
                  // double, unless that would lose precision of an integer beyond ±2^53
                  value = reader.TryGetInt64(out var l) && l is > 1L << 53 or < -(1L << 53)
                    ? (object)l // without the cast the conditional's type is double
                    : reader.GetDouble();
                  break;
                default:
                  // not a scalar value (object, array, null,...) => skip the entire sub-tree
                  value = null;
                  reader.Skip();
                  break;
              }

              break;
            default:
              // unknown property => skip the entire sub-tree
              reader.Skip();
              break;
          }

          break;
        }
        default:
          continue;
      }
    }

    throw new JsonException();
  }

  /// <inheritdoc />
  public override void Write(Utf8JsonWriter writer, MetricValue value, JsonSerializerOptions options)
  {
    writer.WriteStartObject();

    writer.WriteString(nameof(value.Id), value.Id);

    writer.WritePropertyName(nameof(value.Timestamp));
    JsonSerializer.Serialize(writer, value.Timestamp, options);

    writer.WritePropertyName(nameof(value.Value));
    JsonSerializer.Serialize(writer, value.Value, options);

    writer.WriteEndObject();
  }
}