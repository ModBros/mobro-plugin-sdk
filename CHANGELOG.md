# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## Unreleased

### Added

* Metrics with a `Custom` value type accept values, without validation (they were rejected before)
* `secret` settings field (`SettingsFieldSecret`, `SettingsBuilder.OfTypeSecret()`) for passwords, API keys and the like

### Changed

* Text metric values that are JSON or XML are rejected, as MoBro rejects them. Documented that MoBro caps text values
  at 1024 characters and removes HTML tags

### Fixed

* Metric value validation matches MoBro's:
  * a text value that only becomes JSON once its HTML tags are removed (e.g. `<b>{"a": 1}</b>`) is rejected
  * an ISO 8601 duration in weeks (`P1W`) or beyond the range of `TimeSpan` is rejected
  * core metric type, currency and category ids are only recognized by name, not by number (`"3"`) or as a comma
    separated list. This applies to item registration as well
* The JSON schemas of the plugin config match what MoBro accepts:
  * the settings field schemas include the base schema via `allOf` (`extends` is no draft-07 keyword, so a field's
    `name`, `label` and `description` were never validated) and reject unknown properties, e.g. a `defaultValue` on
    a `secret` or a misspelled `regex`
  * nullable properties accept `null`
  * missing limits are added (at most 32 settings and 1 to 128 select options, lengths of `displayName`, `author`,
    `assembly`, `defaultValue` and `regex`), the dependency `link` is limited to 128 characters, the number of
    dependencies is limited by `maxItems` instead of `maxLength`, and a dependency's `description` has to be a string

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
