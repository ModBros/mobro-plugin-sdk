using System;
using System.IO;
using Ardalis.GuardClauses;
using Microsoft.Extensions.Logging;
using MoBro.Plugin.SDK.Exceptions;

namespace MoBro.Plugin.SDK.Services;

/// <summary>
/// Implementation of <see cref="IMoBroFileManager"/> for local testing.
/// </summary>
public sealed class MoBroFileManager : IMoBroFileManager
{
  private readonly ILogger _logger;
  private readonly string _storagePath;

  /// <summary>
  /// Instantiates a new MoBroFileManager
  /// </summary>
  /// <param name="storagePath">The path to the storage directory</param>
  /// <param name="logger">An instance of <see cref="ILogger"/></param>
  public MoBroFileManager(string storagePath, ILogger logger)
  {
    _logger = logger;
    _storagePath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(storagePath));
    Directory.CreateDirectory(_storagePath);
  }

  /// <inheritdoc />
  public bool Exists(string fileName) => File.Exists(AbsPath(fileName));

  /// <inheritdoc />
  public void WriteText(string fileName, string content)
  {
    File.WriteAllText(WritePath(fileName), content);
    _logger.LogDebug("Wrote {CharCount} chars to file: {File}", content.Length, fileName);
  }

  /// <inheritdoc />
  public void WriteBytes(string fileName, byte[] content)
  {
    File.WriteAllBytes(WritePath(fileName), content);
    _logger.LogDebug("Wrote {ByteCount} bytes to file: {File}", content.Length, fileName);
  }

  /// <inheritdoc />
  public string ReadText(string fileName) => File.ReadAllText(AbsPath(fileName));

  /// <inheritdoc />
  public byte[] ReadBytes(string fileName) => File.ReadAllBytes(AbsPath(fileName));

  /// <inheritdoc />
  public bool Delete(string fileName)
  {
    var path = AbsPath(fileName);
    if (!File.Exists(path)) return false;

    File.Delete(path);
    _logger.LogDebug("Deleted file: {File}", fileName);
    return true;
  }

  private string WritePath(string file)
  {
    var path = AbsPath(file);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    return path;
  }

  private string AbsPath(string file)
  {
    Guard.Against.NullOrWhiteSpace(file);

    string fullPath;
    try
    {
      fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(_storagePath, file)));
    }
    catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
    {
      throw new PluginException($"Invalid file name: {file}", e).AddDetail("file", file);
    }

    if (fullPath.Length <= _storagePath.Length ||
        !fullPath.StartsWith(_storagePath, StringComparison.OrdinalIgnoreCase) ||
        !IsDirectorySeparator(fullPath[_storagePath.Length]))
    {
      throw new PluginException($"File name must not point outside of the plugin data directory: {file}")
        .AddDetail("file", file);
    }

    return fullPath;
  }

  private static bool IsDirectorySeparator(char c)
  {
    return c == Path.DirectorySeparatorChar || c == Path.AltDirectorySeparatorChar;
  }
}