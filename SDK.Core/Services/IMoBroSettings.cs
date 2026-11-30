using MoBro.Plugin.SDK.Exceptions;

namespace MoBro.Plugin.SDK.Services;

/// <summary>
/// Access to the plugin's settings values.
/// </summary>
/// <remarks>
/// <para>
/// The supported value types are <see cref="string"/>, <see cref="int"/>, <see cref="bool"/> and
/// <see cref="double"/>. Use the type matching the settings field:
/// <list type="bullet">
/// <item><c>checkbox</c>: <see cref="bool"/></item>
/// <item><c>number</c>: <see cref="double"/> (or <see cref="int"/> if the value is always a whole number)</item>
/// <item><c>string</c>, <c>secret</c> and <c>select</c>: <see cref="string"/></item>
/// </list>
/// </para>
/// <para>
/// The settings values never change during the lifetime of a plugin instance. If the user changes the settings, a new
/// plugin instance is created (see <see cref="IMoBroPlugin"/>).
/// </para>
/// </remarks>
public interface IMoBroSettings
{
  /// <summary>
  /// Gets the current setting value for a given key.
  /// </summary>
  /// <param name="key">The key of the setting to get the value for.</param>
  /// <typeparam name="T">The type to get the settings value in (e.g. bool).</typeparam>
  /// <returns>The current value of the setting.</returns>
  /// <exception cref="System.ArgumentNullException">The key is null.</exception>
  /// <exception cref="System.ArgumentException">The key is empty.</exception>
  /// <exception cref="PluginSettingsException">The setting does not exist or is not set, the value can not be parsed
  /// as <typeparamref name="T"/> or <typeparamref name="T"/> is not a supported type.</exception>
  T GetValue<T>(string key);

  /// <summary>
  /// Gets the current setting value for a given key. If no value is set, the given default value is returned instead.
  /// </summary>
  /// <param name="key">The key of the setting to get the value for.</param>
  /// <param name="defaultValue">The default value to return in case the setting has no value.</param>
  /// <typeparam name="T">The type of the settings value (e.g. bool).</typeparam>
  /// <returns>The current value of the setting if set; the default value otherwise.</returns>
  /// <exception cref="System.ArgumentNullException">The key is null.</exception>
  /// <exception cref="System.ArgumentException">The key is empty.</exception>
  /// <exception cref="PluginSettingsException">The value can not be parsed as <typeparamref name="T"/> or
  /// <typeparamref name="T"/> is not a supported type.</exception>
  T GetValue<T>(string key, T defaultValue);

  /// <summary>
  /// Gets the current setting value for a given key.
  /// </summary>
  /// <param name="key">The key of the setting to get.</param>
  /// <param name="value">
  /// When this method returns, the value associated with the specified key, if the key is found;
  /// otherwise, the default value for the type of the value parameter. This parameter is passed uninitialized
  /// </param>
  /// <typeparam name="T">The type to get the settings value in (e.g. bool).</typeparam>
  /// <returns>true if the setting with the specified key is found and its value can be parsed as
  /// <typeparamref name="T"/>; otherwise false.</returns>
  /// <exception cref="System.ArgumentNullException">The key is null.</exception>
  /// <exception cref="System.ArgumentException">The key is empty.</exception>
  /// <exception cref="PluginSettingsException"><typeparamref name="T"/> is not a supported type.</exception>
  bool TryGetValue<T>(string key, out T? value);
}
