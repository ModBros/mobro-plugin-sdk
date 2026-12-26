# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## 1.4.0 - Unreleased

### Added

* `platforms` field in the JSON schema of the plugin config, for the operating systems a plugin runs on (`windows`,
  `linux`)

## 1.3.0 - 2026-12-01

### Added

* Metrics with a `Custom` value type accept values of up to 16384 characters that can be serialized to JSON (they were
  rejected before)
* `secret` settings field (`SettingsFieldSecret`, `SettingsBuilder.OfTypeSecret()`) for passwords, API keys and the like
* `IMoBroPersistenceManager.TryGet` to tell a missing key apart from stored default data
* `IMoBroFileManager.Delete`, and writing a file now creates missing sub-directories
* `IMoBroScheduler` overloads for asynchronous tasks (`Func<Task>`), and overloads taking a `CancellationToken` to remove a single scheduled task
* Both NuGet packages include the README, so it is shown on nuget.org
* `MoBroPluginActivator`, which creates plugin instances by constructor injection. MoBro and the local
  `MoBroPluginWrapper` both use it, so a plugin is instantiated by the same rules in both
* A plugin's constructor can take an `ILogger<T>` with the plugin's own type as `T`

### Changed

* **Breaking for own implementations:** `IMoBroScheduler`, `IMoBroPersistenceManager` and `IMoBroFileManager` have new
  members without a default implementation. A class implementing one of them (e.g. a test fake) has to implement
  them as well. A plugin built against this version that uses one of the new members requires a MoBro version that
  ships `MoBro.Plugin.SDK.Core` 1.3.0 or later
* **Local storage moved:** a locally run plugin stores its persisted data in the 'persistence' sub-directory of the
  storage directory (default 'data'). Move the files of a previous version from 'data' to 'data/persistence' to keep
  them
* **Like MoBro, invalid items and values of unregistered metrics no longer throw:** `IMoBroService.Register` logs a
  warning and skips an invalid item (a category or group with its whole tree) instead of throwing a
  `MoBroItemValidationException`, and a value of a metric that is not registered is ignored instead of throwing a
  `MetricValueValidationException`. A locally run plugin failed where MoBro carried on. An invalid value of a
  registered metric still throws
* A `MetricValue` timestamp given as a local `DateTime` (e.g. `DateTime.Now`) is converted to UTC, also when set
  through the `Timestamp` property (object initializer or `with`). It was stored as is and so treated as UTC, shifting
  it by the UTC offset
* Text metric values that are JSON or XML are stored as no value, as MoBro sends them as no value
* The JSON schemas of the plugin config use JSON Schema 2020-12 instead of draft-07
* Expanded the API documentation: plugin lifecycle and constructor injection, registration and value update rules,
  what happens when a scheduled task fails, the supported settings value types and the exceptions of the services
  and builders
* The XML docs of `Category.SubCategories`, `Group.SubGroups`, `IMoBroService.Register`/`Unregister` and the
  `CategoryId`/`GroupId` of metrics and actions describe how MoBro handles sub categories and sub groups
* The `MoBro.Plugin.SDK` package depends on Quartz 4 (was 3). A plugin referencing Quartz 3 itself has to move to
  Quartz 4 as well

### Fixed

* Metric value validation now matches MoBro
* Date and time metric values passed as strings were parsed using the current culture instead of the invariant culture
* The JSON schemas of the plugin config did not match what MoBro accepts
* Files written with `IMoBroFileManager` were deleted on the next start of a locally run plugin that also uses
  `IMoBroPersistenceManager`. Both now use their own sub-directory of the storage directory ('files' and 'persistence')
* Persisted data could not be read back as a base class or interface of the stored type
* The builders created invalid core type and category ids under some cultures (e.g. `ıcon` instead of `icon` on
  Turkish systems)
* A failed `MoBroPluginWrapper.ApplySettings` left the wrapper holding the previous, already disposed plugin instance
* A locally run plugin with several public constructors was created through one of them, while MoBro refuses to
  load it. The error of an unsupported constructor parameter now names the parameter and its type
* `MetricValueConverter` read integers above 2^53 back with a different value
* A failed `IMoBroPersistenceManager.Put` of a new key left an entry pointing to a missing file in the index file
* `IMoBroScheduler.Interval` accepted a zero interval, running the task in a busy loop, and `IMoBroScheduler.Cron` threw
  a `FormatException` for an invalid cron string. Both now throw an `ArgumentException`
* Pushing a `default(MetricValue)` threw a misleading `ArgumentNullException` instead of a
  `MetricValueValidationException`
* Assigning a lazy sequence (e.g. a LINQ query) to `MetricType.Units`, `Action.Settings`, `Category.SubCategories` or
  `Group.SubGroups` made `Register` throw an `InvalidCastException`
* `MoBroPluginWrapper.ApplySettings` disposed the previous plugin instance without calling `Shutdown`/`ShutdownAsync`
* A failing scheduled job of a locally run plugin kept being executed, while MoBro terminates the plugin. All scheduled
  jobs are now removed after the first failure
* `MoBroScheduler.Pause` had no effect when called before the first task was scheduled
* An `OperationCanceledException` thrown by a scheduled task after its own cancellation token was cancelled was
  treated as a plugin error, removing all scheduled tasks
* `MoBroScheduler` kept the cancellation callback of every finished one-off task until its token was cancelled
* The `MoBroService` of a locally run plugin now handles sub categories and sub groups like MoBro: they are validated
  and registered as items of their own (so metrics and actions can be assigned to them), a category or group nesting
  deeper than 3 levels or using an id twice is skipped, and unregistering a category or group also unregisters its
  sub items
* A `Custom` metric value containing `NaN` or infinity threw an `ArgumentException` instead of a
  `MetricValueValidationException`
* `MoBroPluginWrapper.InvokeAction` silently ignored an unknown action id, so a test with a mistyped id passed. It now
  throws an `ArgumentException`
* A `MoBroPluginWrapper.ApplySettings` whose previous plugin instance threw in `Shutdown` kept that instance, so every
  later `ApplySettings` failed on it again. The instance is now disposed and its items unregistered either way
* `MoBroPluginBuilder.WithStorageDirectory` accepted a `null` or empty path, storing the data in the current directory
* Registering an item with a `null` id or label threw an `ArgumentNullException` or `NullReferenceException` instead of
  being skipped as invalid
* `MetricBuilder.OfGroup(Group)` threw a `NullReferenceException` for a `null` group instead of an
  `ArgumentNullException`
* The exception message of a failed `IMoBroPersistenceManager.Put` ran the key into the message text

## 1.2.0 - 2026-09-06

### Added

* MoBroScheduler now implements IDisposable 

### Changed

* Cache the resolved value type per metric to speed up metric value updates
* Extended unit test coverage (services, settings, item and metric value validation, plugin wrapper)
* Updated dependencies
* Reuse existing persistence and file manager instances when applying new settings instead of creating new ones

### Fixed

* Unit validation checked the 'FromBase' formula twice and never validated the 'ToBase' formula
* ClearRegistration did not clear the metric values of the unregistered items
* Registering a null item threw a NullReferenceException instead of an ArgumentNullException
* Truncating a label threw an exception if the maximum allowed length was less than 4 characters
* Disposing the plugin wrapper did not shut down the scheduler
* Multiple MoBroScheduler instances shared one process wide Quartz scheduler
* Deserializing a MetricValue failed if the value was a JSON object or array, or if unknown properties were present
* Clearing the persistence manager left the data files of the cleared entries behind on disk
* Item validation errors always reported the field 'Id' instead of the actual invalid field, and only the first error
  was included in the message
* The file manager did not confine file names to the plugin data directory
* Building an item twice with the same builder returned items sharing the same backing collection
* Building an incomplete item threw an exception leaking the internal field name instead of a clear message
* Disposing the plugin wrapper more than once shut down the plugin repeatedly instead of being a no-op
* Scheduling a task on an already disposed scheduler threw an ObjectDisposedException about an internal semaphore
  instead of a clear message
* The persistence manager was not thread safe
* Reading a settings value that could not be parsed threw a raw FormatException instead of a
  PluginSettingsException, and TryGetValue threw instead of returning false
* Integer settings values were parsed using the current culture instead of the invariant culture

## 1.1.1 - 2026-02-10

### Fix

* Validation error was thrown when running a plugin locally that registers items with long names

## 1.1.0 - 2026-01-27

### Added

* Allow plugins to define (external) dependencies

### Changed

* Set target to net10.0
* Updated dependencies

## 1.0.3 - 2025-06-12

### Added

* Write content to a temporary file first in MoBroPersistenceManager
* Interfaces for categorized and labeled items

### Changed

* Use concurrent dictionary in MoBroService
* Increased the max length of Ids to 256 characters

### Fixed

* Moved validation attributes from interface to implementing classes
* Some missing and incorrect ID validation attributes

## 1.0.2 - 2025-06-01

### Added

* Core metric type and value type for 'boolean' metrics
* Additional fields for the json configuration: Homepage, Repository, Tags

### Changed

* Removed core category 'Audio'
* Make services public

### Fixed

* Metric stage was skipped for action builder
* Corrected default value for 'executionMode' in json configuration to 'AdminBackground'

## 1.0.1 - 2025-03-17

### Fixed

* Downgraded Microsoft.Extensions.Logging and Serilog.Extensions.Logging to v8.0.0 to be compatible with the MoBro data
  service

## 1.0.0 - 2025-01-12

Official 1.0 release  
No functional changes compared to latest 0.X version

## 0.6.0 - 2024-11-21

### Added

* Added name of invalid field to MoBroItemValidationException
* Added execution mode to json plugin configuration

## 0.5.0 - 2024-10-18

### Added

* Added optional metric to action representing the value adjusted or influenced by that action

### Changed

* Moved 'Resume' and 'Pause' functionality from plugin interface to scheduler
* Updated dependencies
* Removed possibility for actions to return results

## 0.4.0 - 2024-09-03

### Added

* Added function to IMoBroService to get all currently registered items
* Added additional guard clauses
* Added IMoBroPersistenceManager service
* Added IMoBroFileManager
* Additional validation on item registration
* Added Shutdown function to IMoBroPlugin

### Changed

* Expose function publicly to set additional detail in PluginException
* Updated to .NET 8

## 0.3.0 - 2023-07-27

### Added

* Added function to IMoBroService to get the current value of a metric

### Changed

* Seal all model classes
* Removed interfaces for certain model classes
* Removed IDisposable interface from IMoBroPlugin
* Moved Category and Group models to separate folder

## 0.2.0 - 2023-07-03

### Added

* Allow to use DateTimeOffset for MetricValue
* Validation for metric values and plugin items when running locally
* Mapping function from CoreMetricType to the associated MetricValueType
* New 'Currency' MetricValueType
* New core metric types for currencies

### Changed

* Adjusted default logging template for console
* Split project up into separate SDK and SDK.Core projects
* Moved unit test previously located in the MoBro service repository

### Fixed

* Corrected property name for default value of setting fields

## 0.1.9 - 2023-05-14

### Added

* Json schema for 'mobro_plugin_config.json'
* NuGet package icon
* Plugin wrapper to locally test and debug plugins without the need for the actual MoBro service

## 0.1.8 - 2023-04-10

### Fixed

* Fixed order of newly added 'Audio' core category

## 0.1.7 - 2023-03-31

### Added

* Added new 'Audio' core category
* Added new 'Angle' core metric type

## 0.1.6 - 2023-03-08

### Changed

* Renamed key of numeric settings field from 'numeric' to 'number'

## 0.1.5 - 2023-01-23

### Added

* Support for basic actions
* Pause and resume functions in the MoBroPlugin interface
* Allow to pass additional error details in plugin exceptions
* Option to actively notify service of an unrecoverable error
* Scheduler for recurring tasks

### Changed

* Switched from polling metrics to the plugin pushing value updates to the service
* Metric value as struct to avoid unnecessary allocations
* Renamed core category 'sound' to 'media'
* Removed core metric type 'miscellaneous'
* Adjustments to the MoBroPlugin and MoBroService interfaces
* Adjustments to the MoBro item builders
* Upgraded to .NET 7

## 0.0.1 - 2022-10-17

First test release
