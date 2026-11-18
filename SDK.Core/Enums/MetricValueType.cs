namespace MoBro.Plugin.SDK.Enums;

/// <summary>
/// Types of supported metric values
/// </summary>
public enum MetricValueType
{
  /// <summary>
  /// A custom value (custom poco,...). MoBro passes a string through as it is and serializes anything else to JSON.
  /// A value that can't be serialized or is longer than 16384 characters is invalid.
  /// </summary>
  Custom,

  /// <summary>
  /// A simple string value. MoBro caps it at 1024 characters and removes HTML tags; JSON and XML values are sent as
  /// no value.
  /// </summary>
  String,

  /// <summary>
  /// Any numeric value
  /// </summary>
  Numeric,

  /// <summary>
  /// An ISO 8601 duration string or C# TimeSpan object
  /// </summary>
  Duration,

  /// <summary>
  /// An ISO 8601 date + time string or C# DateTime/DateTimeOffset object
  /// </summary>
  DateTime,

  /// <summary>
  /// An ISO 8601 date string or C# DateOnly object
  /// </summary>
  DateOnly,

  /// <summary>
  /// An ISO 8601 time string or C# TimeOnly object
  /// </summary>
  TimeOnly,

  /// <summary>
  /// The id of a registered external resource (icon, image..)
  /// </summary>
  Resource,

  /// <summary>
  /// A numeric value representing a currency amount
  /// </summary>
  Currency,

  /// <summary>
  /// A simple boolean value
  /// </summary>
  Boolean,
}