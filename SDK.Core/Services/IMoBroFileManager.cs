namespace MoBro.Plugin.SDK.Services;

/// <summary>
/// Provides an easy way for the plugin to manage files.
/// Files are automatically stored in the plugin's data directory.
/// File names are relative to that directory and may contain sub-directories (e.g. <c>cache/file.txt</c>).
/// </summary>
public interface IMoBroFileManager
{
  /// <summary>
  /// Checks if the specified file exists.
  /// </summary>
  /// <param name="fileName">The name of the file.</param>
  /// <returns><c>true</c> if the file exists; otherwise, <c>false</c>.</returns>
  /// <exception cref="MoBro.Plugin.SDK.Exceptions.PluginException">The file name is invalid or points outside of the plugin's data directory.</exception>
  bool Exists(string fileName);

  /// <summary>
  /// Writes the given text content (UTF-8) to the specified file, replacing the file if it already exists.
  /// Missing sub-directories (e.g. <c>cache/file.txt</c>) are created.
  /// </summary>
  /// <param name="fileName">The name of the file.</param>
  /// <param name="content">The text content to be written.</param>
  /// <exception cref="MoBro.Plugin.SDK.Exceptions.PluginException">The file name is invalid or points outside of the plugin's data directory.</exception>
  void WriteText(string fileName, string content);

  /// <summary>
  /// Writes the given byte array content to the specified file, replacing the file if it already exists.
  /// Missing sub-directories (e.g. <c>cache/file.txt</c>) are created.
  /// </summary>
  /// <param name="fileName">The name of the file.</param>
  /// <param name="content">The byte array content to be written.</param>
  /// <exception cref="MoBro.Plugin.SDK.Exceptions.PluginException">The file name is invalid or points outside of the plugin's data directory.</exception>
  void WriteBytes(string fileName, byte[] content);

  /// <summary>
  /// Reads the text content from the specified file.
  /// </summary>
  /// <param name="fileName">The name of the file.</param>
  /// <returns>The text content of the file.</returns>
  /// <exception cref="MoBro.Plugin.SDK.Exceptions.PluginException">The file name is invalid or points outside of the plugin's data directory.</exception>
  /// <exception cref="System.IO.FileNotFoundException">The file does not exist.</exception>
  string ReadText(string fileName);

  /// <summary>
  /// Reads the byte array content from the specified file.
  /// </summary>
  /// <param name="fileName">The name of the file.</param>
  /// <returns>The byte array content of the file.</returns>
  /// <exception cref="MoBro.Plugin.SDK.Exceptions.PluginException">The file name is invalid or points outside of the plugin's data directory.</exception>
  /// <exception cref="System.IO.FileNotFoundException">The file does not exist.</exception>
  byte[] ReadBytes(string fileName);

  /// <summary>
  /// Deletes the specified file.
  /// </summary>
  /// <param name="fileName">The name of the file.</param>
  /// <returns><c>true</c> if the file was deleted; <c>false</c> if it did not exist.</returns>
  /// <exception cref="MoBro.Plugin.SDK.Exceptions.PluginException">The file name is invalid or points outside of the plugin's data directory.</exception>
  bool Delete(string fileName);
}