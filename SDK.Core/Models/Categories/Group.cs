using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace MoBro.Plugin.SDK.Models.Categories;

/// <summary>
/// Groups items of a common context (E.g. all metrics of the primary GPU) 
/// </summary>
/// <remarks>
/// A group may contain items from different categories
/// </remarks>
public sealed class Group : IMoBroItem, IMoBroLabeledItem
{
  /// <inheritdoc />
  [Required]
  [Length(1, 256)]
  [RegularExpression(@"^[\w\.\-]+$")]
  public required string Id { get; set; }

  /// <summary>
  /// The visible category label
  /// </summary>
  [Required]
  [Length(1, 64)]
  public required string Label { get; set; }

  /// <summary>
  /// An optional further description
  /// </summary>
  [MaxLength(256)]
  public string? Description { get; set; }


  /// <summary>
  /// An optional icon id
  /// </summary>
  [Length(1, 256)]
  [RegularExpression(@"^[\w\.\-]+$")]
  public string? Icon { get; set; }

  /// <summary>
  /// Optional sub groups (at most 10 per group)
  /// </summary>
  /// <remarks>
  /// Every sub group is registered together with this group as a group of its own: metrics and actions can be part of
  /// it and <see cref="Services.IMoBroService.TryGet{T}"/> finds it by its id, which has to be unique within the plugin.
  /// Nesting is limited to 3 levels (group, sub group, sub sub group), MoBro skips deeper ones. Unregistering this group
  /// also unregisters its sub groups. To change the sub groups of a registered group, unregister it and register it
  /// again.
  /// </remarks>
  [MaxLength(10)]
  public IEnumerable<Group>? SubGroups
  {
    get;
    // materialised, as [MaxLength] can not count a lazy sequence
    set => field = value is null or ICollection<Group> ? value : value.ToList();
  } = new List<Group>();
}