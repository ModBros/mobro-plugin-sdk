using System.Globalization;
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
  [InlineData("{\"a\": 1}")]
  [InlineData(" [1, 2] ")]
  [InlineData("<?xml version=\"1.0\"?><root/>")]
  [InlineData("<config><value>1</value></config>")]
  [InlineData("<b>{\"a\": 1}</b>")]
  public void JsonOrXmlTextIsStoredAsNoValueTest(string value)
  {
    RegisterMetric(CoreMetricType.Text);
    _service.UpdateMetricValue("m1", "previous");

    _service.UpdateMetricValue("m1", value);

    Assert.NotNull(_service.GetMetricValue("m1"));
    Assert.Null(_service.GetMetricValue("m1")?.Value);
  }

  [Fact]
  public void TextWithHalfASurrogatePairIsAcceptedTest()
  {
    RegisterMetric(CoreMetricType.Text);

    foreach (var value in new[] { "[Now playing \uD83C]", "{\uD83D}", "<b>[\uD83C]</b>" })
    {
      _service.UpdateMetricValue("m1", value);
      Assert.Equal(value, _service.GetMetricValue("m1")?.Value);
    }
  }

  [Theory]
  [InlineData("de-AT", CoreMetricType.DateTime, "12/31/2024 10:00:00", true)]
  [InlineData("de-AT", CoreMetricType.DateTime, "31.12.2024 10:00:00", false)]
  [InlineData("de-AT", CoreMetricType.Date, "12/31/2024", true)]
  [InlineData("de-AT", CoreMetricType.Date, "31.12.2024", false)]
  [InlineData("fi-FI", CoreMetricType.Time, "12:00:00", true)]
  [InlineData("fi-FI", CoreMetricType.Time, "12.00.00", false)]
  public void DateAndTimeStringsDoNotDependOnTheCultureTest(string culture, CoreMetricType type, string value,
    bool accepted)
  {
    RegisterMetric(type);
    var previous = CultureInfo.CurrentCulture;
    CultureInfo.CurrentCulture = new CultureInfo(culture);
    try
    {
      if (accepted) _service.UpdateMetricValue("m1", value);
      else Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", value));
    }
    finally
    {
      CultureInfo.CurrentCulture = previous;
    }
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
  public void CustomValueIsPassedThroughTest()
  {
    RegisterCustomType(MetricValueType.Custom);

    var poco = new { A = 1 };
    _service.UpdateMetricValue("m1", "<b>{\"a\": 1}</b>");
    Assert.Equal("<b>{\"a\": 1}</b>", _service.GetMetricValue("m1")?.Value);
    _service.UpdateMetricValue("m1", poco);
    Assert.Same(poco, _service.GetMetricValue("m1")?.Value);
  }

  [Fact]
  public void CustomValueOfMaximumLengthIsAcceptedTest()
  {
    RegisterCustomType(MetricValueType.Custom);
    var value = new string('x', 16 * 1024);

    _service.UpdateMetricValue("m1", value);

    Assert.Equal(value, _service.GetMetricValue("m1")?.Value);
  }

  [Fact]
  public void CustomValueExceedingMaximumLengthIsRejectedTest()
  {
    RegisterCustomType(MetricValueType.Custom);

    Assert.Throws<MetricValueValidationException>(() =>
      _service.UpdateMetricValue("m1", new string('x', 16 * 1024 + 1)));
    // the limit applies to the serialized value
    Assert.Throws<MetricValueValidationException>(() =>
      _service.UpdateMetricValue("m1", new { A = new string('x', 16 * 1024) }));
  }

  [Fact]
  public void CustomValueThatCanNotBeSerializedIsRejectedTest()
  {
    RegisterCustomType(MetricValueType.Custom);
    var cycle = new Dictionary<string, object>();
    cycle["self"] = cycle;

    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", cycle));
    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", typeof(string)));
    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", new { A = double.NaN }));
    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", double.PositiveInfinity));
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
  public void ValueForInvalidIdIsIgnoredTest()
  {
    // no metric can be registered with an invalid id, so like MoBro this is a value of an unregistered metric
    _service.UpdateMetricValue("invalid id", 5);

    Assert.Empty(_service.GetMetricValues());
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
  public void ValueOfUnregisteredMetricIsIgnoredTest()
  {
    RegisterMetric(CoreMetricType.Numeric);
    _service.UpdateMetricValue("m1", 42);

    _service.Unregister("m1");
    _service.UpdateMetricValue("m1", 42);

    Assert.Null(_service.GetMetricValue("m1"));
  }

  [Fact]
  public void ValueAfterClearedRegistrationIsIgnoredTest()
  {
    RegisterMetric(CoreMetricType.Numeric);
    _service.UpdateMetricValue("m1", 42);

    _service.ClearRegistration();
    _service.UpdateMetricValue("m1", 42);

    Assert.Null(_service.GetMetricValue("m1"));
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
