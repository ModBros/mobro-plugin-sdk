using System;
using System.Collections.Generic;
using System.IO;
using Ardalis.GuardClauses;
using Microsoft.Extensions.Logging;
using MoBro.Plugin.SDK.Services;
using Serilog;
using Serilog.Events;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace MoBro.Plugin.SDK;

/// <summary>
/// Builder to create a local <see cref="IMoBroPlugin"/> instance for testing.
/// </summary>
public sealed class MoBroPluginBuilder
{
  private readonly Type _pluginType;
  private readonly IDictionary<string, string> _settings = new Dictionary<string, string>();
  private string _storageDir = Path.Join(Directory.GetCurrentDirectory(), "data");
  private LogEventLevel _logLevel = LogEventLevel.Debug;
  private ILogger? _logger;

  private MoBroPluginBuilder(Type type)
  {
    _pluginType = type;
  }

  /// <summary>
  /// Creates a plugin of the given type.
  /// </summary>
  /// <typeparam name="T">The plugin type</typeparam>
  /// <returns>The builder</returns>
  public static MoBroPluginBuilder Create<T>() where T : IMoBroPlugin
  {
    return new MoBroPluginBuilder(typeof(T));
  }

  /// <summary>
  /// Sets initial settings values.
  /// </summary>
  /// <param name="settings">The initial settings values</param>
  /// <returns>The builder</returns>
  /// <exception cref="ArgumentNullException">The settings are null.</exception>
  public MoBroPluginBuilder WithSettings(IDictionary<string, string> settings)
  {
    foreach (var (key, value) in Guard.Against.Null(settings))
    {
      _settings[key] = value;
    }

    return this;
  }

  /// <summary>
  /// Sets a single initial settings value.
  /// </summary>
  /// <param name="key">The key of the settings field</param>
  /// <param name="value">The settings value</param>
  /// <returns>The builder</returns>
  /// <exception cref="ArgumentNullException">The key or the value is null.</exception>
  /// <exception cref="ArgumentException">The key is empty or whitespace.</exception>
  public MoBroPluginBuilder WithSetting(string key, string value)
  {
    _settings[Guard.Against.NullOrWhiteSpace(key)] = Guard.Against.Null(value);
    return this;
  }

  /// <summary>
  /// Sets the log level (default = Debug) of the default logger. Has no effect if a custom logger is set via
  /// <see cref="WithLogger"/>.
  /// </summary>
  /// <param name="logLevel">The log level</param>
  /// <returns>The builder</returns>
  public MoBroPluginBuilder WithLogLevel(LogEventLevel logLevel)
  {
    _logLevel = logLevel;
    return this;
  }

  /// <summary>
  /// Sets a custom logger and overrides the default one.
  /// </summary>
  /// <param name="logger">The logger to set</param>
  /// <returns>The builder</returns>
  /// <exception cref="ArgumentNullException">The logger is null.</exception>
  public MoBroPluginBuilder WithLogger(ILogger logger)
  {
    _logger = Guard.Against.Null(logger);
    return this;
  }

  /// <summary>
  /// Sets a custom storage directory for the <see cref="IMoBroPersistenceManager"/> and <see cref="IMoBroFileManager"/>
  /// services. Each uses its own sub-directory ('persistence' and 'files').
  /// (Default: 'data' in the current working directory, which is usually the output directory of the project)
  /// </summary>
  /// <param name="path">The path to the directory</param>
  /// <returns>The builder</returns>
  /// <exception cref="ArgumentNullException">The path is null.</exception>
  /// <exception cref="ArgumentException">The path is empty or whitespace.</exception>
  public MoBroPluginBuilder WithStorageDirectory(string path)
  {
    _storageDir = Guard.Against.NullOrWhiteSpace(path);
    return this;
  }

  /// <summary>
  /// Creates a <see cref="MoBroPluginWrapper"/> and inits the <see cref="IMoBroPlugin"/>.
  /// If no custom logger is set via <see cref="WithLogger"/>, this configures a console logger and assigns it to the
  /// global Serilog <c>Log.Logger</c>.
  /// </summary>
  /// <returns>The <see cref="MoBroPluginWrapper"/></returns>
  /// <exception cref="MoBro.Plugin.SDK.Exceptions.PluginException">The plugin can not be instantiated (e.g. its
  /// constructor has a parameter that is not an injectable service).</exception>
  /// <remarks>Exceptions thrown by the constructor or the <c>Init</c> methods of the plugin are passed on.</remarks>
  public MoBroPluginWrapper Build()
  {
    if (_logger == null)
    {
      Log.Logger = new LoggerConfiguration()
        .MinimumLevel.Is(_logLevel)
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("System", LogEventLevel.Warning)
        .MinimumLevel.Override("Quartz", LogEventLevel.Warning)
        .MinimumLevel.Override("Serilog", LogEventLevel.Warning)
        .WriteTo.Console(outputTemplate: "{Timestamp:HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
        .CreateLogger();

      _logger = LoggerFactory
        .Create(builder => { builder.AddSerilog(); })
        .CreateLogger<MoBroPluginWrapper>();
    }

    return new MoBroPluginWrapper(_pluginType, _settings, _storageDir, _logger);
  }
}