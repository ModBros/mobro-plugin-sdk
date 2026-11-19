using System;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Models.Metrics;
using MoBro.Plugin.SDK.Models.Resources;
using MoBro.Plugin.SDK.Services;

namespace MoBro.Plugin.SDK.Extensions;

/// <summary>
/// Extension functions for <see cref="MetricValue"/>
/// </summary>
internal static class MetricValueExtensions
{
  // the longest custom value MoBro accepts (MetricValueFormat.CustomMaxLength in MoBro.Common)
  private const int CustomMaxLength = 16 * 1024;

  private static readonly Regex IdValidationRegex = new(@"^[\w\.\-]+$", RegexOptions.Compiled);

  private static readonly Regex Iso8601DurationRegex = new(
    @"^(-?)P(?=\d|T\d)(?:(\d+)Y)?(?:(\d+)M)?(?:(\d+)([DW]))?(?:T(?:(\d+)H)?(?:(\d+)M)?(?:(\d+(?:\.\d+)?)S)?)?$",
    RegexOptions.Compiled
  );

  /// <summary>
  /// Resolves the <see cref="MetricValueType"/> a value of the metric with the given id must conform to.
  /// </summary>
  /// <param name="mobroService">The <see cref="IMoBroService"/> instance</param>
  /// <param name="metricId">The id of the metric</param>
  /// <returns>The <see cref="MetricValueType"/> of the metric</returns>
  /// <exception cref="MetricValueValidationException">
  /// In case the id is invalid, the metric is not registered or its type is unknown
  /// </exception>
  internal static MetricValueType ResolveValueType(this IMoBroService mobroService, string metricId)
  {
    // check for valid id
    if (!IdValidationRegex.IsMatch(metricId))
    {
      throw new MetricValueValidationException(metricId, $"Invalid id for metric value: {metricId}");
    }

    // check whether metric is registered
    if (!mobroService.TryGet<Metric>(metricId, out var metric))
    {
      throw new MetricValueValidationException(metricId,
        $"Unexpected metric value. Metric with id {metricId} not registered");
    }

    // get ValueType of metric
    if (mobroService.TryGet<MetricType>(metric.TypeId, out var type))
    {
      return type.ValueType;
    }

    if (metric.TypeId.TryParseCoreId<CoreMetricType>(out var coreType))
    {
      return coreType.GetValueType();
    }

    if (metric.TypeId.IsCoreId<CoreMetricTypeCurrency>())
    {
      return MetricValueType.Currency;
    }

    throw new MetricValueValidationException(metricId, $"Unknown type '{metric.TypeId}' for metric {metricId}");
  }

  /// <summary>
  /// Validates a <see cref="MetricValue"/> against the <see cref="MetricValueType"/> of its metric.
  /// </summary>
  /// <param name="metricValue">The <see cref="MetricValue"/></param>
  /// <param name="valueType">The <see cref="MetricValueType"/> the value must conform to</param>
  /// <param name="mobroService">The <see cref="IMoBroService"/> instance</param>
  /// <exception cref="MetricValueValidationException">In case the value is invalid</exception>
  internal static void Validate(this in MetricValue metricValue, MetricValueType valueType, IMoBroService mobroService)
  {
    // no additional validation for null values
    if (metricValue.Value is null) return;

    // specific validation based on value type
    switch (valueType)
    {
      case MetricValueType.Custom:
        ValidateCustom(metricValue);
        break;
      case MetricValueType.String:
        ValidateString(metricValue);
        break;
      case MetricValueType.Numeric:
      case MetricValueType.Currency:
        ValidateNumeric(metricValue);
        break;
      case MetricValueType.Duration:
        ValidateDuration(metricValue);
        break;
      case MetricValueType.DateTime:
        ValidateDateTime(metricValue);
        break;
      case MetricValueType.DateOnly:
        ValidateDateOnly(metricValue);
        break;
      case MetricValueType.TimeOnly:
        ValidateTimeOnly(metricValue);
        break;
      case MetricValueType.Resource:
        ValidateResource(metricValue, mobroService);
        break;
      case MetricValueType.Boolean:
        ValidateBoolean(metricValue);
        break;
      default:
        throw new MetricValueValidationException(metricValue.Id,
          $"Unknown metric value type '{valueType}' for metric '{metricValue.Id}'");
    }
  }

  // MoBro passes a string through as it is and serializes anything else to JSON
  private static void ValidateCustom(MetricValue metricValue)
  {
    string serialized;
    try
    {
      serialized = metricValue.Value as string ?? JsonSerializer.Serialize(metricValue.Value);
    }
    // ArgumentException: NaN and infinity, which have no JSON representation
    catch (Exception e) when (e is JsonException or NotSupportedException or ArgumentException)
    {
      throw new MetricValueValidationException(metricValue.Id,
        $"Custom value of metric '{metricValue.Id}' can not be serialized to JSON");
    }

    if (serialized.Length > CustomMaxLength)
    {
      throw new MetricValueValidationException(metricValue.Id,
        $"Custom value of metric '{metricValue.Id}' exceeds the maximum length of {CustomMaxLength} characters");
    }
  }

  private static void ValidateString(MetricValue metricValue)
  {
    if (metricValue.Value is not string)
    {
      throw InvalidType(MetricValueType.String, metricValue);
    }
  }

  private static void ValidateNumeric(MetricValue metricValue)
  {
    if (!IsNumber(metricValue.Value))
    {
      throw InvalidType(MetricValueType.Numeric, metricValue);
    }
  }

  private static void ValidateDuration(MetricValue metricValue)
  {
    switch (metricValue.Value)
    {
      case TimeSpan:
        break;
      case string str:
        if (!IsIso8601Duration(str))
        {
          throw new MetricValueValidationException(metricValue.Id,
            $"Duration value for metric '{metricValue.Id}' does not conform to ISO8601");
        }

        break;
      default:
        throw InvalidType(MetricValueType.Duration, metricValue);
    }
  }

  // MoBro converts the duration with XmlConvert, which has no weeks and throws beyond the range of TimeSpan - both
  // pass the regex
  private static bool IsIso8601Duration(string value)
  {
    if (!Iso8601DurationRegex.IsMatch(value)) return false;
    try
    {
      XmlConvert.ToTimeSpan(value);
      return true;
    }
    catch (Exception e) when (e is FormatException or OverflowException)
    {
      return false;
    }
  }

  private static void ValidateDateTime(MetricValue metricValue)
  {
    switch (metricValue.Value)
    {
      case DateTime:
        break;
      case DateTimeOffset:
        break;
      case string str:
        if (!DateTimeOffset.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
          throw new MetricValueValidationException(metricValue.Id,
            $"Value of metric '{metricValue.Id}' can not be parsed to DateTimeOffset: {str}");
        }

        break;
      default:
        throw InvalidType(MetricValueType.DateTime, metricValue);
    }
  }


  private static void ValidateDateOnly(MetricValue metricValue)
  {
    switch (metricValue.Value)
    {
      case DateOnly date:
        break;
      case string str:
        if (!DateOnly.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
          throw new MetricValueValidationException(metricValue.Id,
            $"Value of metric '{metricValue.Id}' can not be parsed to DateOnly: {str}");
        }

        break;
      default:
        throw InvalidType(MetricValueType.DateOnly, metricValue);
    }
  }

  private static void ValidateTimeOnly(MetricValue metricValue)
  {
    switch (metricValue.Value)
    {
      case TimeOnly:
        break;
      case string str:
        if (!TimeOnly.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
          throw new MetricValueValidationException(metricValue.Id,
            $"Value of metric '{metricValue.Id}' can not be parsed to TimeOnly: {str}");
        }

        break;
      default:
        throw InvalidType(MetricValueType.TimeOnly, metricValue);
    }
  }

  private static void ValidateResource(MetricValue metricValue, IMoBroService moBroService)
  {
    if (metricValue.Value is not string stringVal)
    {
      throw InvalidType(MetricValueType.Resource, metricValue);
    }

    if (!moBroService.TryGet<IResource>(stringVal, out _))
    {
      throw new MetricValueValidationException(metricValue.Id,
        $"Invalid value for metric '{metricValue.Id}': Resource with id '{stringVal}' not registered");
    }
  }

  private static void ValidateBoolean(in MetricValue metricValue)
  {
    switch (metricValue.Value)
    {
      case bool:
        break;
      case string str:
        if (!bool.TryParse(str, out _))
        {
          throw new MetricValueValidationException(metricValue.Id,
            $"Value of metric '{metricValue.Id}' can not be parsed to boolean: {str}");
        }

        break;
      default:
        throw InvalidType(MetricValueType.Boolean, metricValue);
    }
  }

  private static bool IsNumber(object? obj) => obj switch
  {
    null => false,
    string str => double.TryParse(str, NumberStyles.Float, CultureInfo.InvariantCulture, out _),
    _ => obj is sbyte
      or byte
      or short
      or ushort
      or int
      or uint
      or long
      or ulong
      or float
      or double
      or decimal
  };

  private static MetricValueValidationException InvalidType(MetricValueType type, MetricValue metricValue) => new(
    metricValue.Id,
    $"Invalid value for metric '{metricValue.Id}' of ValueType '{type}': {metricValue.Value}"
  );
}