namespace MoBro.Plugin.SDK.Services;

/// <summary>
/// Provides an easy way for the plugin to serialize and persist arbitrary objects to disk.
/// Objects are persisted to the plugin's data directory and remain accessible between plugin starts.
/// </summary>
/// <remarks>
/// Objects are serialized to JSON using <c>System.Text.Json</c>, so only types that can be serialized and deserialized
/// that way (e.g. with public properties and a parameterless or matching constructor) can be persisted.
/// </remarks>
public interface IMoBroPersistenceManager
{
  /// <summary>
  /// Stores data with the specified key, replacing any data already stored with that key.
  /// The data is written to disk immediately.
  /// </summary>
  /// <typeparam name="T">The type of data to store.</typeparam>
  /// <param name="key">The unique key to identify the data.</param>
  /// <param name="data">The data to be stored.</param>
  /// <exception cref="System.ArgumentNullException">The key or the data is null.</exception>
  /// <exception cref="System.ArgumentException">The key is empty.</exception>
  /// <exception cref="MoBro.Plugin.SDK.Exceptions.PluginException">The data can not be serialized.</exception>
  void Put<T>(string key, T data);

  /// <summary>
  /// Retrieves data associated with the specified key.
  /// </summary>
  /// <typeparam name="T">The type of data to retrieve.</typeparam>
  /// <param name="key">The key to identify the data.</param>
  /// <returns>The stored data, or default(T) if the key is not found, the object is not of type T or can not be
  /// deserialized.</returns>
  T? Get<T>(string key);

  /// <summary>
  /// Tries to retrieve data associated with the specified key.
  /// Unlike <see cref="Get{T}"/>, this allows to distinguish a missing key from stored default data
  /// (e.g. <c>null</c> or <c>0</c>).
  /// </summary>
  /// <typeparam name="T">The type of data to retrieve.</typeparam>
  /// <param name="key">The key to identify the data.</param>
  /// <param name="data">The stored data, or default(T) if the key is not found, the object is not of type T or can
  /// not be deserialized.</param>
  /// <returns>True if data of type T was found for the key; otherwise, false.</returns>
  bool TryGet<T>(string key, out T? data);

  /// <summary>
  /// Removes data associated with the specified key.
  /// </summary>
  /// <param name="key">The key to identify the data to remove.</param>
  /// <returns>True if data was removed; otherwise, false.</returns>
  bool Remove(string key);

  /// <summary>
  /// Checks if data associated with the specified key exists in the store.
  /// </summary>
  /// <param name="key">The key to check for existence.</param>
  /// <returns>True if data with the key exists; otherwise, false.</returns>
  bool Exists(string key);

  /// <summary>
  /// Deletes all data.
  /// </summary>
  void Clear();
}
