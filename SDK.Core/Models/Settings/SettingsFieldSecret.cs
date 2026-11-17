using System.ComponentModel.DataAnnotations;

namespace MoBro.Plugin.SDK.Models.Settings;

/// <summary>
/// A textual settings field holding a secret (e.g. a password or an API key). MoBro accepts a new value for it but never
/// hands the current value back out, so it has no default value.
/// </summary>
public sealed class SettingsFieldSecret : SettingsFieldBase
{
  /// <summary>
  /// An optional regex to validate the field
  /// </summary>
  [MaxLength(128)]
  public string? Regex { get; set; }

  /// <summary>
  /// Creates a new <see cref="SettingsFieldSecret"/>
  /// </summary>
  /// <param name="name">The name (key) of field</param>
  /// <param name="label">The visible label of the field</param>
  /// <param name="description">An optional description of the field</param>
  /// <param name="required">Whether the field is required</param>
  public SettingsFieldSecret(string name, string label, string? description, bool required) :
    base(name, label, description, required)
  {
  }
}
