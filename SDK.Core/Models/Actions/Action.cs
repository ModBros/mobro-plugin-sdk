using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using MoBro.Plugin.SDK.Models.Categories;
using MoBro.Plugin.SDK.Models.Metrics;
using MoBro.Plugin.SDK.Models.Settings;
using MoBro.Plugin.SDK.Services;

namespace MoBro.Plugin.SDK.Models.Actions;

/// <summary>
/// An action represents something that is invokable at any time and then performs a certain task.
/// An action must be assigned to a registered <see cref="Category"/>
/// </summary>
public sealed class Action : IMoBroItem, IMoBroLabeledItem, IMoBroCategorizedItem
{
  /// <inheritdoc />
  [Required]
  [Length(1, 256)]
  [RegularExpression(@"^[\w\.\-]+$")]
  public required string Id { get; set; }

  /// <summary>
  /// The textual name of the action
  /// </summary>
  [Required]
  [Length(1, 64)]
  public required string Label { get; set; }

  /// <summary>
  /// An optional textual description
  /// </summary>
  [MaxLength(256)]
  public string? Description { get; set; }

  /// <summary>
  /// The category this action is assigned to (id of a registered <see cref="Category"/>, a sub category included)
  /// </summary>
  [Required]
  [Length(1, 256)]
  [RegularExpression(@"^[\w\.\-]+$")]
  public required string CategoryId { get; set; }

  /// <summary>
  /// An optional group this action is part of (id of a registered <see cref="Group"/>, a sub group included)
  /// </summary>
  [Length(1, 256)]
  [RegularExpression(@"^[\w\.\-]+$")]
  public string? GroupId { get; set; }

  /// <summary>
  /// An optional metric that represents the value this action adjusts or influences (id of a registered <see cref="Metric"/>)
  /// </summary>
  [Length(1, 256)]
  [RegularExpression(@"^[\w\.\-]+$")]
  public string? MetricId { get; set; }

  /// <summary>
  /// The handler that will be called whenever this action is invoked
  /// </summary>
  [Required]
  public required Func<IMoBroSettings, Task> Handler { get; set; }

  /// <summary>
  /// Settings exposed by this specific action
  /// </summary>
  [MaxLength(32)]
  public IEnumerable<SettingsFieldBase> Settings
  {
    get;
    // materialised, as [MaxLength] can not count a lazy sequence
    set => field = value is null or ICollection<SettingsFieldBase> ? value! : value.ToList();
  } = new List<SettingsFieldBase>();
}