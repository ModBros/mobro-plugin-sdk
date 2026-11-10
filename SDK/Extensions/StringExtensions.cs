using System;
using System.Linq;

namespace MoBro.Plugin.SDK.Extensions;

/// <summary>
/// A static class that provides extension methods for the <see cref="string"/> type.
/// </summary>
internal static class StringExtensions
{
  /// <summary>
  /// Truncates the input string to the specified maximum length. If the string exceeds the maximum length,
  /// it is truncated and suffixed with ellipsis ("...") to indicate content has been omitted.
  /// If the maximum length leaves no room for the ellipsis, the string is cut off without it.
  /// </summary>
  /// <param name="input">The string to truncate.</param>
  /// <param name="maxLength">The maximum length of the string.</param>
  /// <returns>The truncated string if the input length exceeds the maximum length; otherwise, the original string.</returns>
  internal static string Truncate(this string input, int maxLength)
  {
    if (maxLength <= 0) return string.Empty;
    if (input.Length <= maxLength) return input;

    return maxLength > 3 ? $"{input[..(maxLength - 3)]}..." : input[..maxLength];
  }

  /// <summary>
  /// Resolves the name of a value of <typeparamref name="T"/>, in any casing, like MoBro resolves core item ids.
  /// Unlike <see cref="Enum.TryParse{TEnum}(string, bool, out TEnum)"/>, numbers ("3") and comma separated names
  /// ("usd,eur") are not core ids.
  /// </summary>
  internal static bool TryParseCoreId<T>(this string? id, out T value) where T : struct, Enum
  {
    value = default;
    return id != null && Enum.GetNames<T>().Contains(id, StringComparer.OrdinalIgnoreCase) &&
           Enum.TryParse(id, true, out value);
  }

  /// <inheritdoc cref="TryParseCoreId{T}"/>
  internal static bool IsCoreId<T>(this string? id) where T : struct, Enum => id.TryParseCoreId<T>(out _);
}