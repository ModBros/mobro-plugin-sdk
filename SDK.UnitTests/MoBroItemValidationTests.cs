using Microsoft.Extensions.Logging;
using MoBro.Plugin.SDK.Builders;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Extensions;
using MoBro.Plugin.SDK.Models;
using MoBro.Plugin.SDK.Models.Metrics;
using MoBro.Plugin.SDK.Services;
using Moq;
using Action = MoBro.Plugin.SDK.Models.Actions.Action;

namespace MoBro.SDK.UnitTests;

/// <summary>
/// Tests the item validation performed on registration. Like MoBro, an invalid item is logged and skipped instead of
/// failing the registration.
/// </summary>
public class MoBroItemValidationTests
{
  private readonly Mock<ILogger> _logger = new();
  private readonly MoBroService _service;

  public MoBroItemValidationTests()
  {
    _service = new MoBroService(_logger.Object);
  }

  [Fact]
  public void NullLabelIsRejectedTest()
  {
    var category = new MoBro.Plugin.SDK.Models.Categories.Category { Id = "c1", Label = null! };

    AssertSkipped(category);
  }

  [Fact]
  public void NullIdIsRejectedTest()
  {
    var category = new MoBro.Plugin.SDK.Models.Categories.Category { Id = null!, Label = "label" };

    AssertSkipped(category);
  }

  [Theory]
  [InlineData("with space")]
  [InlineData("with/slash")]
  [InlineData("with:colon")]
  public void InvalidIdIsRejectedTest(string id)
  {
    var category = MoBroItem.CreateCategory().WithId(id).WithLabel("label").Build();

    AssertSkipped(category);
  }

  [Theory]
  [InlineData("valid.id")]
  [InlineData("valid-id")]
  [InlineData("valid_id")]
  public void ValidIdIsAcceptedTest(string id)
  {
    _service.Register(MoBroItem.CreateCategory().WithId(id).WithLabel("label").Build());

    Assert.Single(_service.GetAll());
  }

  [Fact]
  public void CoreCategoryCanNotBeOverwrittenTest()
  {
    var category = MoBroItem.CreateCategory().WithId("cpu").WithLabel("label").Build();

    AssertSkipped(category);
  }

  [Fact]
  public void CoreMetricTypeCanNotBeOverwrittenTest()
  {
    var type = MoBroItem.CreateMetricType()
      .WithId("temperature")
      .WithLabel("label")
      .OfValueType(MetricValueType.Numeric)
      .Build();

    AssertSkipped(type);
  }

  [Fact]
  public void LazyCollectionsAreCountedTest()
  {
    MetricType TypeWithUnits(string id, int count) => new()
    {
      Id = id,
      Label = "label",
      ValueType = MetricValueType.Numeric,
      Units = Enumerable.Range(0, count).Select(i => new Unit
      {
        Label = $"unit{i}",
        Abbreviation = $"u{i}",
        FromBaseFormula = "x",
        ToBaseFormula = "x"
      })
    };

    _service.Register(TypeWithUnits("fits", 3));
    AssertSkipped(TypeWithUnits("too_many", 33));
  }

  [Fact]
  public void CoreCurrencyMetricTypeCanNotBeOverwrittenTest()
  {
    var type = MoBroItem.CreateMetricType()
      .WithId("eur")
      .WithLabel("label")
      .OfValueType(MetricValueType.Currency)
      .Build();

    AssertSkipped(type);
  }

  [Fact]
  public void MetricWithUnregisteredTypeIsRejectedTest()
  {
    _service.Register(MoBroItem.CreateCategory().WithId("cat1").WithLabel("label").Build());

    var metric = MoBroItem.CreateMetric()
      .WithId("m1")
      .WithLabel("label")
      .OfType("unregistered")
      .OfCategory("cat1")
      .OfNoGroup()
      .AsDynamicValue()
      .Build();

    AssertSkipped(metric);
  }

  [Fact]
  public void MetricWithUnregisteredCategoryIsRejectedTest()
  {
    var metric = MoBroItem.CreateMetric()
      .WithId("m1")
      .WithLabel("label")
      .OfType(CoreMetricType.Numeric)
      .OfCategory("unregistered")
      .OfNoGroup()
      .AsDynamicValue()
      .Build();

    AssertSkipped(metric);
  }

  [Fact]
  public void MetricWithUnregisteredGroupIsRejectedTest()
  {
    var metric = MoBroItem.CreateMetric()
      .WithId("m1")
      .WithLabel("label")
      .OfType(CoreMetricType.Numeric)
      .OfCategory(CoreCategory.Cpu)
      .OfGroup("unregistered")
      .AsDynamicValue()
      .Build();

    AssertSkipped(metric);
  }

  [Fact]
  public void MetricReferencingCoreCategoryIsAcceptedTest()
  {
    var metric = MoBroItem.CreateMetric()
      .WithId("m1")
      .WithLabel("label")
      .OfType(CoreMetricType.Numeric)
      .OfCategory(CoreCategory.Cpu)
      .OfNoGroup()
      .AsDynamicValue()
      .Build();

    _service.Register(metric);

    Assert.Single(_service.GetAll<Metric>());
  }

  [Fact]
  public void ActionWithoutHandlerIsRejectedTest()
  {
    // the builder enforces a handler, so the model has to be created directly
    var action = new Action
    {
      Id = "a1",
      Label = "label",
      CategoryId = "cpu",
      Handler = null!
    };

    AssertSkipped(action);
  }

  [Fact]
  public void ActionReferencingUnregisteredMetricIsRejectedTest()
  {
    var action = MoBroItem.CreateAction()
      .WithId("a1")
      .WithLabel("label")
      .OfCategory(CoreCategory.Cpu)
      .OfNoGroup()
      .WithMetric("unregistered")
      .WithHandler(_ => { })
      .Build();

    AssertSkipped(action);
  }

  [Fact]
  public void ValidActionIsAcceptedTest()
  {
    var action = MoBroItem.CreateAction()
      .WithId("a1")
      .WithLabel("label")
      .OfCategory(CoreCategory.Cpu)
      .OfNoGroup()
      .WithNoMetric()
      .WithHandler(_ => { })
      .Build();

    _service.Register(action);

    Assert.Single(_service.GetAll<Action>());
  }

  [Fact]
  public void ValidUnitsAreAcceptedTest()
  {
    var type = MoBroItem.CreateMetricType()
      .WithId("custom.type")
      .WithLabel("label")
      .OfValueType(MetricValueType.Numeric)
      .WithBaseUnit(u => u.WithLabel("base").WithAbbreviation("b").Build())
      .WithDerivedUnit(u => u
        .WithConversionFormula("x * 2", "x / 2")
        .WithLabel("derived")
        .WithAbbreviation("d")
        .Build())
      .Build();

    _service.Register(type);

    Assert.Single(_service.GetAll<MetricType>());
  }

  [Theory]
  // invalid 'from base' formula
  [InlineData("2", "x / 2")]
  [InlineData("", "x / 2")]
  // invalid 'to base' formula
  [InlineData("x * 2", "2")]
  [InlineData("x * 2", "")]
  public void InvalidUnitConversionFormulaIsRejectedTest(string fromBase, string toBase)
  {
    var type = MoBroItem.CreateMetricType()
      .WithId("custom.type")
      .WithLabel("label")
      .OfValueType(MetricValueType.Numeric)
      .WithDerivedUnit(u => u
        .WithConversionFormula(fromBase, toBase)
        .WithLabel("derived")
        .WithAbbreviation("d")
        .Build())
      .Build();

    AssertSkipped(type);
  }

  [Fact]
  public void ItemReferencingUnregisteredIconIsRejectedTest()
  {
    var category = MoBroItem.CreateCategory()
      .WithId("cat1")
      .WithLabel("label")
      .WithIcon("unregistered")
      .Build();

    AssertSkipped(category);
  }

  [Fact]
  public void ValidationErrorReportsTheOffendingFieldTest()
  {
    var type = new MetricType
    {
      Id = "custom.type",
      Label = "label",
      ValueType = MetricValueType.Numeric,
      Icon = new string('a', 300)
    };

    AssertSkipped(type);
    var exception = Assert.Throws<MoBroItemValidationException>(() => type.Validate(_service));

    Assert.Equal("custom.type", exception.Details["itemId"]);
    Assert.Equal(nameof(MetricType.Icon), exception.Details["field"]);
    Assert.Contains("Icon", exception.Message);
  }

  private void AssertSkipped(IMoBroItem item)
  {
    _service.Register(item);

    Assert.DoesNotContain(_service.GetAll(), i => ReferenceEquals(i, item));
    _logger.Verify(l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(),
      It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
  }
}
