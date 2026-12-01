using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Models;
using MoBro.Plugin.SDK.Models.Metrics;

namespace MoBro.Plugin.SDK.Services;

/// <summary>
/// Allows the plugin to interact with MoBro (e.g. register items, update metric values,...).
/// </summary>
public interface IMoBroService
{
  /// <summary>
  /// Registers new items with the service.
  /// The items are registered one after the other, in the given order (see <see cref="Register(IMoBroItem)"/>).
  /// If an item is invalid, the items before it remain registered.
  /// </summary>
  /// <param name="items">The items to register.</param>
  /// <remarks>
  /// A category or group is registered together with its sub categories or sub groups, each as an item of its own.
  /// </remarks>
  /// <exception cref="System.ArgumentNullException">The items are null.</exception>
  /// <exception cref="MoBroItemValidationException">
  /// One of the items or their sub categories / sub groups is invalid, nested deeper than 3 levels, or an id is used
  /// more than once within a category or group
  /// </exception>
  void Register(IEnumerable<IMoBroItem> items);

  /// <summary>
  /// Registers a new item with the service.
  /// </summary>
  /// <remarks>
  /// <list type="bullet">
  /// <item>Registering an item with the id of an already registered item replaces that item.</item>
  /// <item>Items an item references (e.g. the <see cref="MetricType"/>, category and group of a <see cref="Metric"/>,
  /// or the icon of a category) must be registered before it. Core types and core categories are always known.</item>
  /// <item>Labels and descriptions exceeding their maximum length are truncated instead of rejected.</item>
  /// <item>Ids longer than 36 characters are mapped to a shorter id for internal use in MoBro.</item>
  /// <item>A category or group is registered together with its sub categories or sub groups, each as an item of its
  /// own. The whole tree is validated first, so an invalid sub item registers nothing of it.</item>
  /// </list>
  /// </remarks>
  /// <param name="item">The item to register.</param>
  /// <exception cref="System.ArgumentNullException">The item is null.</exception>
  /// <exception cref="MoBroItemValidationException">
  /// The item or one of its sub categories / sub groups is invalid or references an item that is not registered, is
  /// nested deeper than 3 levels, or an id is used more than once within the category or group
  /// </exception>
  void Register(IMoBroItem item);

  /// <summary>
  /// Unregister items with the service. See <see cref="Unregister(string)"/>.
  /// </summary>
  /// <param name="ids">The ids of the items to unregister.</param>
  /// <remarks>A category or group is unregistered together with all of its sub categories or sub groups.</remarks>
  /// <exception cref="System.ArgumentNullException">The ids are null.</exception>
  void Unregister(IEnumerable<string> ids);

  /// <summary>
  /// Unregister an item with the service. Unregistering a <see cref="Metric"/> also removes its current value.
  /// An id that is not registered is ignored.
  /// </summary>
  /// <param name="id">The id of the item to unregister.</param>
  /// <remarks>A category or group is unregistered together with all of its sub categories or sub groups.</remarks>
  /// <exception cref="System.ArgumentNullException">The id is null.</exception>
  /// <exception cref="System.ArgumentException">The id is empty.</exception>
  void Unregister(string id);

  /// <summary>
  /// Gets all registered items
  /// </summary>
  /// <returns>All registered items</returns>
  IEnumerable<IMoBroItem> GetAll();

  /// <summary>
  /// Gets all registered items of a given type
  /// </summary>
  /// <typeparam name="T">The type of the item</typeparam>
  /// <returns>All registered items of the given type</returns>
  IEnumerable<T> GetAll<T>() where T : IMoBroItem;

  /// <summary>
  /// Gets the registered item associated with the specified id.
  /// </summary>
  /// <param name="id">The id of the item to get</param>
  /// <param name="item">When this method returns, contains the registered item associated with the specified id; otherwise null.</param>
  /// <typeparam name="T">The type of the item</typeparam>
  /// <returns>true if an item with the given id and type is registered; otherwise false</returns>
  /// <exception cref="System.ArgumentNullException">The id is null.</exception>
  /// <exception cref="System.ArgumentException">The id is empty.</exception>
  bool TryGet<T>(string id, [MaybeNullWhen(false)] out T item) where T : IMoBroItem;

  /// <summary>
  /// Clears (=unregisters) all currently registered items and their metric values.
  /// </summary>
  void ClearRegistration();

  /// <summary>
  /// Push a new value for one or more registered <see cref="Metric"/>s.
  /// The values are applied one after the other (see <see cref="UpdateMetricValue(in MetricValue)"/>).
  /// If a value is invalid, the values before it remain applied.
  /// </summary>
  /// <param name="values">The <see cref="MetricValue"/>s</param>
  /// <exception cref="System.ArgumentNullException">The collection is null.</exception>
  /// <exception cref="MetricValueValidationException">One of the metric values is invalid</exception>
  void UpdateMetricValues(IEnumerable<MetricValue> values);

  /// <summary>
  /// Push a new value for one registered <see cref="Metric"/>.
  /// The value must match the <see cref="MetricValueType"/> of the metric's <see cref="MetricType"/>.
  /// A text value (<see cref="MetricValueType.String"/>) that is JSON or XML is stored as no value.
  /// </summary>
  /// <param name="value">The <see cref="MetricValue"/></param>
  /// <exception cref="MetricValueValidationException">The metric value is invalid, has no id or the metric is not
  /// registered</exception>
  void UpdateMetricValue(in MetricValue value);

  /// <summary>
  /// Push a new value for a registered <see cref="Metric"/>.
  /// See <see cref="UpdateMetricValue(in MetricValue)"/>.
  /// </summary>
  /// <param name="id">The id of the metric</param>
  /// <param name="value">The new value of the metric</param>
  /// <param name="timestamp">The date and time the value was recorded or measured at. A local time
  /// (<see cref="DateTimeKind.Local"/>, e.g. <see cref="DateTime.Now"/>) is converted to UTC, any other time is
  /// treated as UTC.</param>
  /// <exception cref="System.ArgumentNullException">The id is null.</exception>
  /// <exception cref="System.ArgumentException">The id is empty.</exception>
  /// <exception cref="MetricValueValidationException">The metric value is invalid or the metric is not
  /// registered</exception>
  void UpdateMetricValue(string id, object? value, DateTime timestamp);

  /// <summary>
  /// Push a new value for a registered <see cref="Metric"/> with the timestamp automatically set to <see cref="DateTime.UtcNow"/>.
  /// See <see cref="UpdateMetricValue(in MetricValue)"/>.
  /// </summary>
  /// <param name="id">The id of the metric</param>
  /// <param name="value">The new value of the metric</param>
  /// <exception cref="System.ArgumentNullException">The id is null.</exception>
  /// <exception cref="System.ArgumentException">The id is empty.</exception>
  /// <exception cref="MetricValueValidationException">The metric value is invalid or the metric is not
  /// registered</exception>
  void UpdateMetricValue(string id, object? value);

  /// <summary>
  /// Gets all current metric values.
  /// </summary>
  /// <returns>All current metric values</returns>
  IEnumerable<MetricValue> GetMetricValues();

  /// <summary>
  /// Gets the current value assigned to the metric with the specified id.
  /// </summary>
  /// <param name="id">The id of the metric to get the value for</param>
  /// <returns>The <see cref="MetricValue"/> currently assigned to the metric. 'null' if no value has been assigned.</returns>
  /// <exception cref="System.ArgumentNullException">The id is null.</exception>
  /// <exception cref="System.ArgumentException">The id is empty.</exception>
  MetricValue? GetMetricValue(string id);

  /// <summary>
  /// Notifies the service that an unrecoverable error has occurred.
  /// This will cause the service to terminate the plugin, so do not rely on code after this call being executed.
  /// </summary>
  /// <param name="message">The error message</param>
  /// <exception cref="System.ArgumentNullException">The message is null.</exception>
  /// <exception cref="System.ArgumentException">The message is empty or whitespace.</exception>
  /// <exception cref="PluginException">Thrown to stop the plugin from continuing after the error.</exception>
  void Error(string message);

  /// <summary>
  /// Notifies the service that an unrecoverable error has occurred.
  /// This will cause the service to terminate the plugin, so do not rely on code after this call being executed.
  /// </summary>
  /// <param name="exception">The occurred exception</param>
  /// <exception cref="System.ArgumentNullException">The exception is null.</exception>
  /// <exception cref="PluginException">Thrown to stop the plugin from continuing after the error.</exception>
  void Error(Exception exception);

  /// <summary>
  /// Sets the status of a specified dependency.
  /// </summary>
  /// <param name="dependencyName">The name of the dependency to update.</param>
  /// <param name="dependencyStatus">The status of the dependency.</param>
  /// <exception cref="System.ArgumentNullException">The dependency name is null.</exception>
  /// <exception cref="System.ArgumentException">The dependency name is empty or whitespace.</exception>
  void SetDependencyStatus(string dependencyName, DependencyStatus dependencyStatus);
}
