using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Ardalis.GuardClauses;
using Microsoft.Extensions.Logging;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Extensions;
using MoBro.Plugin.SDK.Models;
using MoBro.Plugin.SDK.Models.Categories;
using MoBro.Plugin.SDK.Models.Metrics;

namespace MoBro.Plugin.SDK.Services;

/// <summary>
/// Implementation of <see cref="IMoBroService"/> for local testing.
/// </summary>
public sealed class MoBroService : IMoBroService
{
  private readonly ILogger _logger;
  private readonly IDictionary<string, IMoBroItem> _items;
  private readonly IDictionary<string, MetricValue> _metricValues;

  // resolving the value type of a metric requires multiple lookups, so it is cached for the value updates
  private readonly IDictionary<string, MetricValueType> _metricValueTypes;

  // child id -> parent id of the registered sub-categories and sub-groups
  private readonly IDictionary<string, string> _parents = new ConcurrentDictionary<string, string>();

  private const int IdShortenLength = 36;

  // the levels MoBro accepts, the root included (root, child, grandchild)
  private const int MaxNestingDepth = 3;

  /// <summary>
  /// Instantiates a new MoBroService
  /// </summary>
  /// <param name="logger">An instance of <see cref="ILogger"/></param>
  public MoBroService(ILogger logger)
  {
    _logger = logger;
    _items = new ConcurrentDictionary<string, IMoBroItem>();
    _metricValues = new ConcurrentDictionary<string, MetricValue>();
    _metricValueTypes = new ConcurrentDictionary<string, MetricValueType>();
  }

  /// <inheritdoc />
  public void Register(IEnumerable<IMoBroItem> items)
  {
    foreach (var item in Guard.Against.Null(items))
    {
      Register(item);
    }
  }

  /// <inheritdoc />
  public void Register(IMoBroItem item)
  {
    Guard.Against.Null(item);

    List<(IMoBroItem Item, string? Parent)> items;
    try
    {
      // like MoBro, the sub-categories and sub-groups are registered as items of their own
      items = item switch
      {
        Category category => Flatten(category, c => c.SubCategories),
        Group group => Flatten(group, g => g.SubGroups),
        _ => [(item, null)]
      };

      // the whole tree is validated first, so an invalid sub-item registers nothing of it
      foreach (var (i, _) in items) i.TruncateLabels().Validate(this);
    }
    catch (MoBroItemValidationException e)
    {
      // like MoBro, an invalid item is logged and skipped instead of failing the plugin
      _logger.LogWarning("Skipping registration of invalid item '{ItemId}': {Reason}", item.Id, e.Message);
      return;
    }

    foreach (var (i, parent) in items)
    {
      _items[i.Id] = i;
      if (parent == null) _parents.Remove(i.Id);
      else _parents[i.Id] = parent;

      _logger.LogInformation("Registered {ItemType}: {ItemId}", i.GetType().Name, i.Id);
      if (i.Id.Length > IdShortenLength)
      {
        _logger.LogInformation(
          "ID '{ItemId}' exceeds length of {ItemIdMaxLength} and will be mapped to a shorter ID for internal use in MoBro",
          i.Id, IdShortenLength
        );
      }
    }

    _metricValueTypes.Clear();
  }

  /// <inheritdoc />
  public void Unregister(IEnumerable<string> ids)
  {
    foreach (var id in Guard.Against.Null(ids))
    {
      Unregister(id);
    }
  }

  /// <inheritdoc />
  public void Unregister(string id)
  {
    Guard.Against.NullOrEmpty(id);

    // like MoBro, a category or group is unregistered together with its sub-items
    foreach (var child in _parents.Where(p => p.Value == id).Select(p => p.Key).ToList()) Unregister(child);
    _parents.Remove(id);

    _items.Remove(id);
    _metricValues.Remove(id);
    _metricValueTypes.Clear();
    _logger.LogInformation("Unregistered Item: {ItemId}", id);
  }

  /// <inheritdoc />
  public IEnumerable<IMoBroItem> GetAll()
  {
    return _items.Values;
  }

  /// <inheritdoc />
  public IEnumerable<T> GetAll<T>() where T : IMoBroItem
  {
    return _items.Values
      .Where(i => i.GetType().IsAssignableTo(typeof(T)))
      .Cast<T>();
  }

  /// <inheritdoc />
  public bool TryGet<T>(string id, [MaybeNullWhen(false)] out T item) where T : IMoBroItem
  {
    if (_items.TryGetValue(Guard.Against.NullOrEmpty(id), out var knownItem) &&
        knownItem.GetType().IsAssignableTo(typeof(T)))
    {
      item = (T)knownItem;
      return true;
    }

    item = default;
    return false;
  }

  /// <inheritdoc />
  public void ClearRegistration()
  {
    _items.Clear();
    _parents.Clear();
    _metricValues.Clear();
    _metricValueTypes.Clear();
    _logger.LogInformation("Cleared all registrations");
  }

  /// <inheritdoc />
  public void UpdateMetricValues(IEnumerable<MetricValue> values)
  {
    foreach (var v in Guard.Against.Null(values))
    {
      UpdateMetricValue(v);
    }
  }

  /// <inheritdoc />
  public void UpdateMetricValue(in MetricValue value)
  {
    if (value.Id is null)
    {
      throw new MetricValueValidationException("Metric value has no id (was it created with 'default'?)");
    }

    // like MoBro, e.g. a value still pushed after the metric was unregistered
    if (!_items.TryGetValue(value.Id, out var item) || item is not Metric)
    {
      _logger.LogDebug("Ignoring value of metric {MetricId}, which is not registered", value.Id);
      return;
    }

    var valueType = GetMetricValueType(value.Id);
    value.Validate(valueType, this);

    // text is runtime data the plugin author may not control, so like MoBro this is no value instead of an error
    if (valueType == MetricValueType.String && value.Value is string text && text.IsJsonOrXml())
    {
      _logger.LogDebug("Value of metric {MetricId} is JSON or XML, which text metrics don't accept. Stored as no value",
        value.Id);
      _metricValues[value.Id] = value with { Value = null };
      return;
    }

    _metricValues[value.Id] = value;
    _logger.LogDebug("Value of metric {MetricId} updated to: {MetricValue}", value.Id, value.Value);
  }

  /// <inheritdoc />
  public void UpdateMetricValue(string id, object? value, DateTime timestamp)
  {
    UpdateMetricValue(new MetricValue(Guard.Against.NullOrEmpty(id), timestamp, value));
  }

  /// <inheritdoc />
  public void UpdateMetricValue(string id, object? value)
  {
    UpdateMetricValue(new MetricValue(Guard.Against.NullOrEmpty(id), value));
  }

  /// <inheritdoc />
  public IEnumerable<MetricValue> GetMetricValues()
  {
    return _metricValues.Values;
  }

  /// <inheritdoc />
  public MetricValue? GetMetricValue(string id)
  {
    return _metricValues.TryGetValue(Guard.Against.NullOrEmpty(id), out var knownValue) ? knownValue : null;
  }

  /// <summary>
  /// Flattens a category or group and its nested items (pre-order) into the items and the ids of their parents.
  /// </summary>
  /// <exception cref="MoBroItemValidationException">
  /// An item is nested deeper than MoBro allows, or an id is used more than once in the tree (which also ends a cyclic
  /// object graph)
  /// </exception>
  private static List<(IMoBroItem Item, string? Parent)> Flatten<T>(T root, Func<T, IEnumerable<T>?> children)
    where T : IMoBroItem
  {
    var result = new List<(IMoBroItem, string?)>();
    var ids = new HashSet<string>();
    Add(root, null, 1);
    return result;

    void Add(T item, string? parent, int depth)
    {
      if (depth > MaxNestingDepth)
      {
        throw new MoBroItemValidationException(item.Id,
          $"'{item.Id}' is nested deeper than {MaxNestingDepth} levels below '{root.Id}'");
      }

      if (!ids.Add(item.Id))
      {
        throw new MoBroItemValidationException(item.Id, $"Id '{item.Id}' is used more than once below '{root.Id}'");
      }

      result.Add((item, parent));
      foreach (var child in children(item) ?? []) Add(child, item.Id, depth + 1);
    }
  }

  /// <summary>
  /// Gets the <see cref="MetricValueType"/> of the metric with the given id from the cache, resolving and caching
  /// it if not yet present. The cache is invalidated whenever the registered items change.
  /// </summary>
  /// <param name="metricId">The id of the metric</param>
  /// <returns>The <see cref="MetricValueType"/> of the metric</returns>
  /// <exception cref="MetricValueValidationException">
  /// In case the id is invalid, the metric is not registered or its type is unknown
  /// </exception>
  private MetricValueType GetMetricValueType(string metricId)
  {
    if (_metricValueTypes.TryGetValue(metricId, out var cached)) return cached;

    var valueType = this.ResolveValueType(metricId);
    _metricValueTypes[metricId] = valueType;
    return valueType;
  }

  /// <inheritdoc />
  public void Error(string message)
  {
    Guard.Against.NullOrWhiteSpace(message);
    _logger.LogError("Plugin error: {PluginError}", message);
    throw new PluginException("An unexpected plugin error occurred: " + message);
  }

  /// <inheritdoc />
  public void Error(Exception exception)
  {
    Guard.Against.Null(exception);
    _logger.LogError(exception, "Plugin error: {PluginError}", exception.Message);
    throw new PluginException("An unexpected plugin error occurred", exception);
  }

  /// <inheritdoc />
  public void SetDependencyStatus(string dependencyName, DependencyStatus dependencyMet)
  {
    Guard.Against.NullOrWhiteSpace(dependencyName);
    _logger.LogInformation(
      "Status of dependency '{DependencyName}': {DependencyStatus}", dependencyName, dependencyMet
    );
  }
}