using Microsoft.Extensions.Logging;
using MoBro.Plugin.SDK.Builders;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Extensions;
using MoBro.Plugin.SDK.Services;
using Moq;

namespace MoBro.SDK.UnitTests;

/// <summary>
/// Tests the metric value validation performed on every value update.
/// </summary>
public class MetricValueValidationTests
{
  private readonly MoBroService _service;

  public MetricValueValidationTests()
  {
    _service = new MoBroService(new Mock<ILogger>().Object);
  }

  [Theory]
  [InlineData(CoreMetricType.Numeric, 42)]
  [InlineData(CoreMetricType.Numeric, 13.37)]
  [InlineData(CoreMetricType.Numeric, "13.37")]
  [InlineData(CoreMetricType.Temperature, 21)]
  [InlineData(CoreMetricType.Text, "some text")]
  [InlineData(CoreMetricType.Text, "[WARN] disk {almost} full")]
  [InlineData(CoreMetricType.Text, "<b>bold</b>")]
  [InlineData(CoreMetricType.Duration, "PT1H30M")]
  [InlineData(CoreMetricType.DateTime, "2024-01-01T12:00:00+00:00")]
  [InlineData(CoreMetricType.Date, "2024-01-01")]
  [InlineData(CoreMetricType.Time, "12:00:00")]
  [InlineData(CoreMetricType.Boolean, true)]
  [InlineData(CoreMetricType.Boolean, "true")]
  public void ValidValueIsAcceptedTest(CoreMetricType type, object value)
  {
    RegisterMetric(type);

    _service.UpdateMetricValue("m1", value);

    Assert.Equal(value, _service.GetMetricValue("m1")?.Value);
  }

  [Theory]
  [InlineData(CoreMetricType.Text, "{\"a\": 1}")]
  [InlineData(CoreMetricType.Text, " [1, 2] ")]
  [InlineData(CoreMetricType.Text, "<?xml version=\"1.0\"?><root/>")]
  [InlineData(CoreMetricType.Text, "<config><value>1</value></config>")]
  [InlineData(CoreMetricType.Text, "<b>{\"a\": 1}</b>")]
  [InlineData(CoreMetricType.Numeric, "not a number")]
  [InlineData(CoreMetricType.Numeric, true)]
  [InlineData(CoreMetricType.Text, 42)]
  [InlineData(CoreMetricType.Duration, "not a duration")]
  [InlineData(CoreMetricType.Duration, "P1W")]
  [InlineData(CoreMetricType.Duration, "P99999999999D")]
  [InlineData(CoreMetricType.Duration, 42)]
  [InlineData(CoreMetricType.DateTime, "not a date")]
  [InlineData(CoreMetricType.Date, "not a date")]
  [InlineData(CoreMetricType.Time, "not a time")]
  [InlineData(CoreMetricType.Boolean, "not a bool")]
  [InlineData(CoreMetricType.Boolean, 42)]
  public void InvalidValueIsRejectedTest(CoreMetricType type, object value)
  {
    RegisterMetric(type);

    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", value));
    Assert.Null(_service.GetMetricValue("m1"));
  }

  [Theory]
  [InlineData(CoreMetricType.Numeric)]
  [InlineData(CoreMetricType.Text)]
  [InlineData(CoreMetricType.Boolean)]
  public void NullValueIsAcceptedTest(CoreMetricType type)
  {
    RegisterMetric(type);

    _service.UpdateMetricValue("m1", null);

    Assert.Null(_service.GetMetricValue("m1")?.Value);
  }

  [Fact]
  public void TimeSpanIsAcceptedAsDurationTest()
  {
    RegisterMetric(CoreMetricType.Duration);

    _service.UpdateMetricValue("m1", TimeSpan.FromMinutes(5));

    Assert.Equal(TimeSpan.FromMinutes(5), _service.GetMetricValue("m1")?.Value);
  }

  [Fact]
  public void DateTimeIsAcceptedAsDateTimeTest()
  {
    RegisterMetric(CoreMetricType.DateTime);
    var now = DateTime.UtcNow;

    _service.UpdateMetricValue("m1", now);

    Assert.Equal(now, _service.GetMetricValue("m1")?.Value);
  }

  [Fact]
  public void CustomValueIsPassedThroughWithoutValidationTest()
  {
    _service.Register(MoBroItem.CreateMetricType()
      .WithId("custom.type")
      .WithLabel("label")
      .OfValueType(MetricValueType.Custom)
      .Build());
    _service.Register(MoBroItem.CreateMetric()
      .WithId("m1")
      .WithLabel("label")
      .OfType("custom.type")
      .OfCategory(CoreCategory.Miscellaneous)
      .OfNoGroup()
      .AsDynamicValue()
      .Build());

    var poco = new { A = 1 };
    _service.UpdateMetricValue("m1", "<b>{\"a\": 1}</b>");
    Assert.Equal("<b>{\"a\": 1}</b>", _service.GetMetricValue("m1")?.Value);
    _service.UpdateMetricValue("m1", poco);
    Assert.Same(poco, _service.GetMetricValue("m1")?.Value);
  }

  [Fact]
  public void CurrencyMetricAcceptsNumericValueTest()
  {
    _service.Register(MoBroItem.CreateMetric()
      .WithId("m1")
      .WithLabel("label")
      .OfType(CoreMetricTypeCurrency.EUR)
      .OfCategory(CoreCategory.Miscellaneous)
      .OfNoGroup()
      .AsDynamicValue()
      .Build());

    _service.UpdateMetricValue("m1", 9.99);
    Assert.Equal(9.99, _service.GetMetricValue("m1")?.Value);

    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", "not a number"));
  }

  [Fact]
  public void ValueForInvalidIdIsRejectedTest()
  {
    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("invalid id", 5));
  }

  [Fact]
  public void CoreMetricTypeValueTypeMappingTest()
  {
    Assert.Equal(MetricValueType.Numeric, CoreMetricType.Temperature.GetValueType());
    Assert.Equal(MetricValueType.String, CoreMetricType.Text.GetValueType());
    Assert.Equal(MetricValueType.Duration, CoreMetricType.Duration.GetValueType());
    Assert.Equal(MetricValueType.DateTime, CoreMetricType.DateTime.GetValueType());
    Assert.Equal(MetricValueType.DateOnly, CoreMetricType.Date.GetValueType());
    Assert.Equal(MetricValueType.TimeOnly, CoreMetricType.Time.GetValueType());
    Assert.Equal(MetricValueType.Resource, CoreMetricType.Icon.GetValueType());
    Assert.Equal(MetricValueType.Boolean, CoreMetricType.Boolean.GetValueType());
  }

  [Fact]
  public void ReRegisteringMetricWithDifferentTypeIsPickedUpTest()
  {
    RegisterMetric(CoreMetricType.Numeric);
    _service.UpdateMetricValue("m1", 42);

    // re-register the same metric with a different type
    RegisterMetric(CoreMetricType.Text);

    _service.UpdateMetricValue("m1", "some text");
    Assert.Equal("some text", _service.GetMetricValue("m1")?.Value);
    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", 42));
  }

  [Fact]
  public void ReRegisteringMetricTypeWithDifferentValueTypeIsPickedUpTest()
  {
    RegisterCustomType(MetricValueType.Numeric);
    _service.UpdateMetricValue("m1", 42);

    // re-register the same metric type with a different value type
    RegisterCustomType(MetricValueType.String);

    _service.UpdateMetricValue("m1", "some text");
    Assert.Equal("some text", _service.GetMetricValue("m1")?.Value);
    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", 42));
  }

  [Fact]
  public void ValueOfUnregisteredMetricIsRejectedTest()
  {
    RegisterMetric(CoreMetricType.Numeric);
    _service.UpdateMetricValue("m1", 42);

    _service.Unregister("m1");

    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", 42));
  }

  [Fact]
  public void ValueAfterClearedRegistrationIsRejectedTest()
  {
    RegisterMetric(CoreMetricType.Numeric);
    _service.UpdateMetricValue("m1", 42);

    _service.ClearRegistration();

    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", 42));
  }

  private void RegisterCustomType(MetricValueType valueType)
  {
    _service.Register(MoBroItem.CreateMetricType()
      .WithId("custom.type")
      .WithLabel("label")
      .OfValueType(valueType)
      .Build());
    _service.Register(MoBroItem.CreateMetric()
      .WithId("m1")
      .WithLabel("label")
      .OfType("custom.type")
      .OfCategory(CoreCategory.Miscellaneous)
      .OfNoGroup()
      .AsDynamicValue()
      .Build());
  }

  private void RegisterMetric(CoreMetricType type)
  {
    _service.Register(MoBroItem.CreateMetric()
      .WithId("m1")
      .WithLabel("label")
      .OfType(type)
      .OfCategory(CoreCategory.Miscellaneous)
      .OfNoGroup()
      .AsDynamicValue()
      .Build());
  }
}
