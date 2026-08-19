using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using Ardalis.GuardClauses;
using MoBro.Plugin.SDK.Exceptions;

namespace MoBro.Plugin.SDK.Services;

/// <summary>
/// Implementation of <see cref="IMoBroSettings"/> for local testing.
/// </summary>
public sealed class MoBroSettings : IMoBroSettings
{
  private readonly IDictionary<string, string> _settings;

  /// <summary>
  /// Instantiates MoBroSettings
  /// </summary>
  /// <param name="settings">The settings</param>
  public MoBroSettings(IDictionary<string, string>? settings = null)
  {
    _settings = settings ?? ImmutableDictionary<string, string>.Empty;
  }

  /// <inheritdoc />
  public T GetValue<T>(string key)
  {
    Guard.Against.NullOrEmpty(key);
    if (_settings.TryGetValue(key, out var val)) return ParseValue<T>(key, val);
    throw new PluginSettingsException(key, $"Missing setting: {key}", null);
  }

  /// <inheritdoc />
  public T GetValue<T>(string key, T defaultValue)
  {
    Guard.Against.NullOrEmpty(key);
    return _settings.TryGetValue(key, out var val) ? ParseValue<T>(key, val) : defaultValue;
  }

  /// <inheritdoc />
  public bool TryGetValue<T>(string key, out T? value)
  {
    Guard.Against.NullOrEmpty(key);
    if (!_settings.TryGetValue(key, out var val))
    {
      value = default;
      return false;
    }

    return TryParseValue<T>(key, val, out value);
  }

  private static T ParseValue<T>(string key, string value)
  {
    if (TryParseValue<T>(key, value, out var parsed)) return parsed!;

    throw new PluginSettingsException(key, $"Failed to parse settings value of '{key}' as '{typeof(T)}'", null);
  }

  private static bool TryParseValue<T>(string key, string value, out T? parsed)
  {
    var t = typeof(T);
    if (t == typeof(string))
    {
      parsed = (T)(object)value;
      return true;
    }

    if (t == typeof(int))
    {
      if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
      {
        parsed = (T)(object)i;
        return true;
      }

      parsed = default;
      return false;
    }

    if (t == typeof(bool))
    {
      if (bool.TryParse(value, out var b))
      {
        parsed = (T)(object)b;
        return true;
      }

      parsed = default;
      return false;
    }

    if (t == typeof(double))
    {
      if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
      {
        parsed = (T)(object)d;
        return true;
      }

      parsed = default;
      return false;
    }

    throw new PluginSettingsException(key, $"Unsupported settings type '{t}'", null);
  }
}