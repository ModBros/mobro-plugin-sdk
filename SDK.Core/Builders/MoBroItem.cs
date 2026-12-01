using MoBro.Plugin.SDK.Models;
using MoBro.Plugin.SDK.Models.Actions;
using MoBro.Plugin.SDK.Models.Categories;
using MoBro.Plugin.SDK.Models.Metrics;
using MoBro.Plugin.SDK.Models.Resources;

namespace MoBro.Plugin.SDK.Builders;

/// <summary>
/// Builder to create various <see cref="IMoBroItem"/> that can be registered to the service.
/// Each builder enforces the order of its calls through its building stages. Building an item does not validate it
/// (e.g. the id format or label length); items are validated when they are registered with
/// <see cref="Services.IMoBroService.Register(IMoBroItem)"/>.
/// </summary>
public static class MoBroItem
{
  /// <summary>
  /// Builds a new <see cref="Category"/>
  /// </summary>
  /// <returns>The first building stage</returns>
  public static CategoryBuilder.IIdStage CreateCategory() => CategoryBuilder.CreateCategory();

  /// <summary>
  /// Builds a new <see cref="Group"/>
  /// </summary>
  /// <returns>The first building stage</returns>
  public static GroupBuilder.IIdStage CreateGroup() => GroupBuilder.CreateGroup();

  /// <summary>
  /// Builds a new <see cref="IResource"/> (icons, images,...)
  /// </summary>
  /// <returns>The first building stage</returns>
  public static ResourceBuilder.IIdStage CreateResource() => ResourceBuilder.CreateResource();

  /// <summary>
  /// Builds a new <see cref="Metric"/>
  /// </summary>
  /// <returns>The first building stage</returns>
  public static MetricBuilder.IIdStage CreateMetric() => MetricBuilder.CreateMetric();

  /// <summary>
  /// Builds a new <see cref="MetricType"/>
  /// </summary>
  /// <returns>The first building stage</returns>
  public static TypeBuilder.IIdStage CreateMetricType() => TypeBuilder.CreateMetricType();

  /// <summary>
  /// Builds a new <see cref="Action"/>
  /// </summary>
  /// <returns>The first building stage</returns>
  public static ActionBuilder.IIdStage CreateAction() => ActionBuilder.CreateAction();
}