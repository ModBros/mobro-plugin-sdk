using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace MoBro.Plugin.SDK.Models.Categories;

/// <summary>
/// Categorizes items of the same kind (E.g. all CPU related metrics)
/// </summary>
public sealed class Category : IMoBroItem, IMoBroLabeledItem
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
  /// Optional sub categories
  /// </summary>
  [MaxLength(10)]
  public IEnumerable<Category>? SubCategories
  {
    get;
    // materialised, as [MaxLength] can not count a lazy sequence
    set => field = value is null or ICollection<Category> ? value : value.ToList();
  } = new List<Category>();
}