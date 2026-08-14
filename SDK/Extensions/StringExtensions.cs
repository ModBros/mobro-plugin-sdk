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
}