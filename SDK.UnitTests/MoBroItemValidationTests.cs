using Microsoft.Extensions.Logging;
using MoBro.Plugin.SDK.Builders;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Models.Metrics;
using MoBro.Plugin.SDK.Services;
using Moq;
using Action = MoBro.Plugin.SDK.Models.Actions.Action;

namespace MoBro.SDK.UnitTests;

/// <summary>
/// Tests the item validation performed on registration.
/// </summary>
public class MoBroItemValidationTests
{
  private readonly MoBroService _service;

  public MoBroItemValidationTests()
  {
    _service = new MoBroService(new Mock<ILogger>().Object);
  }

  [Fact]
  public void NullLabelIsRejectedTest()
  {
    var category = new MoBro.Plugin.SDK.Models.Categories.Category { Id = "c1", Label = null! };

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(category));
  }

  [Fact]
  public void NullIdIsRejectedTest()
  {
    var category = new MoBro.Plugin.SDK.Models.Categories.Category { Id = null!, Label = "label" };

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(category));
  }

  [Theory]
  [InlineData("with space")]
  [InlineData("with/slash")]
  [InlineData("with:colon")]
  public void InvalidIdIsRejectedTest(string id)
  {
    var category = MoBroItem.CreateCategory().WithId(id).WithLabel("label").Build();

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(category));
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

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(category));
  }

  [Fact]
  public void CoreMetricTypeCanNotBeOverwrittenTest()
  {
    var type = MoBroItem.CreateMetricType()
      .WithId("temperature")
      .WithLabel("label")
      .OfValueType(MetricValueType.Numeric)
      .Build();

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(type));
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
    Assert.Throws<MoBroItemValidationException>(() => _service.Register(TypeWithUnits("too_many", 33)));
  }

  [Fact]
  public void CoreCurrencyMetricTypeCanNotBeOverwrittenTest()
  {
    var type = MoBroItem.CreateMetricType()
      .WithId("eur")
      .WithLabel("label")
      .OfValueType(MetricValueType.Currency)
      .Build();

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(type));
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

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(metric));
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

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(metric));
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

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(metric));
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

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(action));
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

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(action));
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

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(type));
  }

  [Fact]
  public void ItemReferencingUnregisteredIconIsRejectedTest()
  {
    var category = MoBroItem.CreateCategory()
      .WithId("cat1")
      .WithLabel("label")
      .WithIcon("unregistered")
      .Build();

    Assert.Throws<MoBroItemValidationException>(() => _service.Register(category));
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

    var exception = Assert.Throws<MoBroItemValidationException>(() => _service.Register(type));

    Assert.Equal("custom.type", exception.Details["itemId"]);
    Assert.Equal(nameof(MetricType.Icon), exception.Details["field"]);
    Assert.Contains("Icon", exception.Message);
  }
}
