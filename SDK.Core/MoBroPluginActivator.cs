using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using MoBro.Plugin.SDK.Exceptions;

namespace MoBro.Plugin.SDK;

/// <summary>
/// Creates <see cref="IMoBroPlugin"/> instances through constructor injection. MoBro and the SDK's local
/// <c>MoBroPluginWrapper</c> both use it, so a plugin is instantiated by the same rules in both. Plugins do not need to
/// use it themselves.
/// </summary>
/// <remarks>
/// A plugin must be a non-abstract class implementing <see cref="IMoBroPlugin"/> with exactly one public constructor.
/// Every parameter of that constructor must declare one of the types of the given services.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class MoBroPluginActivator
{
  /// <summary>
  /// Checks that a plugin can be created from the given services, without creating it or any of the services.
  /// </summary>
  /// <param name="pluginType">The plugin type</param>
  /// <param name="services">The injectable services, by the type a constructor parameter has to declare</param>
  /// <exception cref="ArgumentNullException"><paramref name="pluginType"/> or <paramref name="services"/> is null.</exception>
  /// <exception cref="PluginException">The type is not a plugin, does not have exactly one public constructor, or a
  /// constructor parameter declares a type that is not one of the <paramref name="services"/>.</exception>
  public static void Validate(Type pluginType, IReadOnlyDictionary<Type, Func<object>> services)
  {
    GetConstructor(pluginType, services);
  }

  /// <summary>
  /// Creates a plugin instance. Only the services its constructor asks for are created.
  /// </summary>
  /// <param name="pluginType">The plugin type</param>
  /// <param name="services">The injectable services, by the type a constructor parameter has to declare</param>
  /// <returns>The plugin instance</returns>
  /// <exception cref="ArgumentNullException"><paramref name="pluginType"/> or <paramref name="services"/> is null.</exception>
  /// <exception cref="PluginException">The plugin can not be created, see <see cref="Validate"/>.</exception>
  /// <remarks>An exception thrown by the plugin's constructor is passed on as is.</remarks>
  public static IMoBroPlugin CreateInstance(Type pluginType, IReadOnlyDictionary<Type, Func<object>> services)
  {
    var constructor = GetConstructor(pluginType, services);
    var args = constructor.GetParameters().Select(p => services[p.ParameterType]()).ToArray();
    return (IMoBroPlugin)constructor.Invoke(BindingFlags.DoNotWrapExceptions, null, args, null);
  }

  private static ConstructorInfo GetConstructor(Type pluginType, IReadOnlyDictionary<Type, Func<object>> services)
  {
    ArgumentNullException.ThrowIfNull(pluginType);
    ArgumentNullException.ThrowIfNull(services);

    if (pluginType.IsAbstract || !typeof(IMoBroPlugin).IsAssignableFrom(pluginType))
    {
      throw new PluginException($"'{pluginType}' is not a non-abstract class implementing {nameof(IMoBroPlugin)}");
    }

    var constructors = pluginType.GetConstructors();
    if (constructors.Length != 1)
    {
      throw new PluginException(
        $"Plugin '{pluginType}' has {constructors.Length} public constructors, exactly one is required");
    }

    var unsupported = constructors[0].GetParameters().FirstOrDefault(p => !services.ContainsKey(p.ParameterType));
    if (unsupported != null)
    {
      throw new PluginException(
        $"Constructor parameter '{unsupported.Name}' of plugin '{pluginType}' has the unsupported type " +
        $"'{unsupported.ParameterType}'. Supported types: {string.Join(", ", services.Keys.Select(t => t.FullName))}");
    }

    return constructors[0];
  }
}
