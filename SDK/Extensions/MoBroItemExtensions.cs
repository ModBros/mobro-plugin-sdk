using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Models;
using MoBro.Plugin.SDK.Models.Categories;
using MoBro.Plugin.SDK.Models.Metrics;
using MoBro.Plugin.SDK.Models.Resources;
using MoBro.Plugin.SDK.Services;
using Action = MoBro.Plugin.SDK.Models.Actions.Action;
using Group = MoBro.Plugin.SDK.Models.Categories.Group;

namespace MoBro.Plugin.SDK.Extensions;

/// <summary>
/// Extension functions for <see cref="IMoBroItem"/>
/// </summary>
internal static class MoBroItemExtensions
{
  private static readonly Regex IdValidationRegex = new(@"^[\w\.\-]+$", RegexOptions.Compiled);

  extension(IMoBroItem item)
  {
    /// <summary>
    /// Truncates the label and description of an <see cref="IMoBroLabeledItem"/> if the item's type
    /// has maximum length constraints defined for these properties.
    /// </summary>
    /// <returns>The <see cref="IMoBroItem"/> with truncated label and description if applicable; otherwise, the original item.</returns>
    internal IMoBroItem TruncateLabels()
    {
      if (item is not IMoBroLabeledItem labeledItem) return item;

      // null despite being required (e.g. 'null!') is reported by Validate()
      if (labeledItem.Label is not null)
      {
        labeledItem.Label = labeledItem.Label
          .Trim()
          .Truncate(GetMaxLength(labeledItem.GetType(), nameof(labeledItem.Label)));
      }

      labeledItem.Description = labeledItem.Description
        ?.Trim()
        .Truncate(GetMaxLength(labeledItem.GetType(), nameof(labeledItem.Description)));

      return item;
    }

    /// <summary>
    /// Validates an <see cref="IMoBroItem"/>
    /// </summary>
    /// <param name="mobroService">The <see cref="IMoBroService"/> instance</param>
    /// <returns>The <see cref="IMoBroItem"/></returns>
    /// <exception cref="MoBroItemValidationException">In case the item is invalid</exception>
    internal IMoBroItem Validate(IMoBroService mobroService)
    {
      // null despite being required (e.g. 'null!')
      if (item.Id is null || !IdValidationRegex.IsMatch(item.Id))
      {
        throw new MoBroItemValidationException($"Invalid id '{item.Id}' for MoBroItem");
      }

      var validationContext = new ValidationContext(item);
      var validationErrors = new List<ValidationResult>();
      if (!Validator.TryValidateObject(item, validationContext, validationErrors, true) && validationErrors.Count > 0)
      {
        var message = string.Join("; ", validationErrors
          .Select(e => e.ErrorMessage)
          .Where(m => !string.IsNullOrWhiteSpace(m))
        );
        if (string.IsNullOrWhiteSpace(message))
        {
          message = $"Invalid MoBroItem '{item.Id}'";
        }

        var field = validationErrors
          .SelectMany(e => e.MemberNames)
          .FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));

        throw field is null
          ? new MoBroItemValidationException(item.Id, message)
          : new MoBroItemValidationException(item.Id, field, message);
      }

      switch (item)
      {
        case Category category:
          ValidateCategory(category, mobroService);
          break;
        case Group group:
          ValidateGroup(group, mobroService);
          break;
        case IResource resource:
          ValidateResource(resource);
          break;
        case MetricType type:
          ValidateMetricType(type, mobroService);
          break;
        case Metric metric:
          ValidateMetric(metric, mobroService);
          break;
        case Action action:
          ValidateAction(action, mobroService);
          break;
        default: throw new MoBroItemValidationException("Unknown item type");
      }

      return item;
    }
  }

  private static void ValidateCategory(Category category, IMoBroService itemRegister)
  {
    if (string.IsNullOrEmpty(category.Label))
    {
      throw new MoBroItemValidationException(category.Id, nameof(category.Label),
        $"Empty label for category '{category.Id}'");
    }

    if (!IdValidationRegex.IsMatch(category.Id))
    {
      throw new MoBroItemValidationException(category.Id, nameof(category.Id), $"Invalid Id '{category.Id}' for category");
    }

    if (category.Id.IsCoreId<CoreCategory>())
    {
      throw new MoBroItemValidationException(category.Id, nameof(category.Id),
        $"Cannot overwrite core category '{category.Id}'");
    }

    if (!string.IsNullOrEmpty(category.Icon) && !itemRegister.TryGet<Icon>(category.Icon, out _))
    {
      throw new MoBroItemValidationException(category.Id, nameof(category.Icon),
        $"Category '{category.Id}' references not registered Icon '{category.Icon}'");
    }
  }

  private static void ValidateGroup(Group group, IMoBroService itemRegister)
  {
    if (string.IsNullOrEmpty(group.Label))
    {
      throw new MoBroItemValidationException(group.Id, nameof(group.Label), $"Empty label for group '{group.Id}'");
    }

    if (!string.IsNullOrEmpty(group.Icon) && !itemRegister.TryGet<Icon>(group.Icon, out _))
    {
      throw new MoBroItemValidationException(group.Id, nameof(group.Icon),
        $"Group '{group.Id}' references not registered Icon '{group.Icon}'");
    }
  }

  private static void ValidateResource(IResource resource)
  {
    switch (resource)
    {
      case Image image:
        if (string.IsNullOrEmpty(image.RelativeFilePath))
        {
          throw new MoBroItemValidationException(resource.Id, nameof(image.RelativeFilePath),
            $"Empty path for Image Resource '{resource.Id}'");
        }

        if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), image.RelativeFilePath)))
        {
          throw new MoBroItemValidationException(resource.Id, nameof(image.RelativeFilePath),
            $"File path does not exist for Image Resource '{resource.Id}'");
        }

        break;

      case Icon icon:

        if (icon.RelativeFilePaths == null || !icon.RelativeFilePaths.Any())
        {
          throw new MoBroItemValidationException(resource.Id, nameof(icon.RelativeFilePaths),
            $"No icon paths set for Icon Resource '{resource.Id}'");
        }

        if (icon.RelativeFilePaths.Any(p => string.IsNullOrWhiteSpace(p.Value)))
        {
          throw new MoBroItemValidationException(resource.Id, nameof(icon.RelativeFilePaths),
            $"One or more empty file paths for Icon Resource '{resource.Id}'");
        }

        if (icon.RelativeFilePaths.Any(p => !File.Exists(Path.Combine(Directory.GetCurrentDirectory(), p.Value))))
        {
          throw new MoBroItemValidationException(resource.Id, nameof(icon.RelativeFilePaths),
            $"One or more file paths do not exist for Icon Resource '{resource.Id}'");
        }

        break;

      default:
        throw new MoBroItemValidationException(resource.Id,
          $"Unknown resource type '{resource.GetType()}' for Resource '{resource.Id}'");
    }
  }

  private static void ValidateMetricType(MetricType type, IMoBroService itemRegister)
  {
    if (string.IsNullOrEmpty(type.Label))
    {
      throw new MoBroItemValidationException(type.Id, nameof(type.Label), $"Empty label for MetricType '{type.Id}'");
    }

    if (type.Id.IsCoreId<CoreMetricType>())
    {
      throw new MoBroItemValidationException(type.Id, nameof(type.Id), $"Cannot overwrite core MetricType '{type.Id}'");
    }

    if (type.Id.IsCoreId<CoreMetricTypeCurrency>())
    {
      throw new MoBroItemValidationException(type.Id, nameof(type.Id),
        $"Cannot overwrite core MetricType currency '{type.Id}'");
    }

    if (!string.IsNullOrEmpty(type.Icon) && !itemRegister.TryGet<Icon>(type.Icon, out _))
    {
      throw new MoBroItemValidationException(type.Id, nameof(type.Icon),
        $"MetricType '{type.Id}' references not registered Icon '{type.Icon}'");
    }

    if (type.BaseUnit is not null)
    {
      ValidateUnit(type.BaseUnit, type.Id);
    }

    if (type.Units is not null)
    {
      foreach (var unit in type.Units)
      {
        ValidateUnit(unit, type.Id);
      }
    }
  }

  private static void ValidateUnit(Unit unit, string typeId)
  {
    if (string.IsNullOrWhiteSpace(unit.Label))
    {
      throw new MoBroItemValidationException(typeId, nameof(unit.Label), $"Empty label for Unit of metric type {typeId}");
    }

    if (string.IsNullOrWhiteSpace(unit.Abbreviation))
    {
      throw new MoBroItemValidationException(typeId, nameof(unit.Abbreviation),
        $"Empty abbreviation for Unit of metric type {typeId}");
    }

    if (string.IsNullOrWhiteSpace(unit.FromBaseFormula) || !unit.FromBaseFormula.Contains('x'))
    {
      throw new MoBroItemValidationException(typeId, nameof(unit.FromBaseFormula),
        $"Invalid 'FromBase' formula for Unit of metric type {typeId}");
    }

    if (string.IsNullOrWhiteSpace(unit.ToBaseFormula) || !unit.ToBaseFormula.Contains('x'))
    {
      throw new MoBroItemValidationException(typeId, nameof(unit.ToBaseFormula),
        $"Invalid 'ToBase' formula for Unit of metric type {typeId}");
    }
  }

  private static void ValidateMetric(Metric metric, IMoBroService itemRegister)
  {
    if (string.IsNullOrEmpty(metric.Label))
    {
      throw new MoBroItemValidationException(metric.Id, nameof(metric.Label), $"Empty label for Metric '{metric.Id}'");
    }

    if (!itemRegister.TryGet<MetricType>(metric.TypeId, out _) && !IsCoreType(metric.TypeId))
    {
      throw new MoBroItemValidationException(metric.Id, nameof(metric.TypeId),
        $"Metric '{metric.Id}' references not registered type '{metric.TypeId}'");
    }

    if (string.IsNullOrWhiteSpace(metric.CategoryId) || !IdValidationRegex.IsMatch(metric.CategoryId))
    {
      throw new MoBroItemValidationException(metric.Id, nameof(metric.CategoryId),
        $"Metric '{metric.Id}' references invalid category id '{metric.CategoryId}'");
    }

    if (!itemRegister.TryGet<Category>(metric.CategoryId, out _) &&
        !metric.CategoryId.IsCoreId<CoreCategory>())
    {
      throw new MoBroItemValidationException(metric.Id, nameof(metric.CategoryId),
        $"Metric '{metric.Id}' references not registered category '{metric.CategoryId}'");
    }

    if (metric.GroupId != null)
    {
      if (!IdValidationRegex.IsMatch(metric.GroupId))
      {
        throw new MoBroItemValidationException(metric.Id, nameof(metric.GroupId),
          $"Metric '{metric.Id}' references invalid group id '{metric.GroupId}'");
      }

      if (!itemRegister.TryGet<Group>(metric.GroupId, out _))
      {
        throw new MoBroItemValidationException(metric.Id, nameof(metric.GroupId),
          $"Metric '{metric.Id}' references not registered group '{metric.GroupId}'");
      }
    }
  }

  private static void ValidateAction(Action action, IMoBroService itemRegister)
  {
    if (string.IsNullOrEmpty(action.Label))
    {
      throw new MoBroItemValidationException(action.Id, nameof(action.Label), $"Empty label for action '{action.Id}'");
    }

    if (string.IsNullOrWhiteSpace(action.CategoryId) || !IdValidationRegex.IsMatch(action.CategoryId))
    {
      throw new MoBroItemValidationException(action.Id, nameof(action.CategoryId),
        $"Action '{action.Id}' references invalid category id '{action.CategoryId}'");
    }

    if (!itemRegister.TryGet<Category>(action.CategoryId, out _) &&
        !action.CategoryId.IsCoreId<CoreCategory>())
    {
      throw new MoBroItemValidationException(action.Id, nameof(action.CategoryId),
        $"Action '{action.Id}' references not registered category '{action.CategoryId}'");
    }

    if (action.GroupId != null)
    {
      if (!IdValidationRegex.IsMatch(action.GroupId))
      {
        throw new MoBroItemValidationException(action.Id, nameof(action.GroupId),
          $"Action '{action.Id}' references invalid group id '{action.GroupId}'");
      }

      if (!itemRegister.TryGet<Group>(action.GroupId, out _))
      {
        throw new MoBroItemValidationException(action.Id, nameof(action.GroupId),
          $"Action '{action.Id}' references not registered group '{action.GroupId}'");
      }
    }

    if (action.MetricId != null)
    {
      if (!IdValidationRegex.IsMatch(action.MetricId))
      {
        throw new MoBroItemValidationException(action.Id, nameof(action.MetricId),
          $"Action '{action.Id}' references invalid metric id '{action.MetricId}'");
      }

      if (!itemRegister.TryGet<Metric>(action.MetricId, out _))
      {
        throw new MoBroItemValidationException(action.Id, nameof(action.MetricId),
          $"Action '{action.Id}' references not registered metric '{action.MetricId}'");
      }
    }

    if (action.Handler is null)
    {
      throw new MoBroItemValidationException(action.Id, nameof(action.Handler),
        $"Action '{action.Id}' has no registered handler");
    }
  }

  private static bool IsCoreType(string id)
  {
    return id.IsCoreId<CoreMetricType>() ||
           id.IsCoreId<CoreMetricTypeCurrency>();
  }

  private static int GetMaxLength(Type type, string property)
  {
    var maxLengthAttribute = (MaxLengthAttribute?)type
      .GetProperty(property)
      ?.GetCustomAttributes(typeof(MaxLengthAttribute), false)
      .FirstOrDefault();

    if (maxLengthAttribute != null) return maxLengthAttribute.Length;

    var lengthAttribute = (LengthAttribute?)type
      .GetProperty(property)
      ?.GetCustomAttributes(typeof(LengthAttribute), false)
      .FirstOrDefault();

    return lengthAttribute?.MaximumLength ?? int.MaxValue;
  }
}