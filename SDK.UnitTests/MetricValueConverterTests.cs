using System.Text.Json;
using MoBro.Plugin.SDK.Json;
using MoBro.Plugin.SDK.Models.Metrics;

namespace MoBro.SDK.UnitTests;

public class MetricValueConverterTests
{
  private readonly JsonSerializerOptions _options = new()
  {
    Converters = { new MetricValueConverter() }
  };

  [Theory]
  [InlineData("\"text\"", "text")]
  [InlineData("5", 5.0)]
  [InlineData("true", true)]
  [InlineData("false", false)]
  [InlineData("null", null)]
  [InlineData("{\"a\":1,\"b\":{\"c\":2}}", null)]
  [InlineData("[1,2,{\"a\":3}]", null)]
  public void ReadValueTest(string valueJson, object? expected)
  {
    var json = $$"""{"Id":"m1","Timestamp":"2024-01-01T00:00:00+00:00","Value":{{valueJson}}}""";

    var metricValue = JsonSerializer.Deserialize<MetricValue>(json, _options);

    Assert.Equal("m1", metricValue.Id);
    Assert.Equal(new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero), metricValue.Timestamp);
    Assert.Equal(expected, metricValue.Value);
  }

  [Fact]
  public void ReadIgnoresUnknownPropertiesTest()
  {
    const string json = """
                        {"Extra":{"a":1},"Id":"m1","Timestamp":"2024-01-01T00:00:00+00:00","Value":42,
                        "More":[1,2],"Last":"x"}
                        """;

    var metricValue = JsonSerializer.Deserialize<MetricValue>(json, _options);

    Assert.Equal("m1", metricValue.Id);
    Assert.Equal(42.0, metricValue.Value);
  }

  [Theory]
  [InlineData(9007199254740993L)]
  [InlineData(long.MaxValue)]
  [InlineData(long.MinValue + 1)]
  public void LargeIntegersKeepPrecisionTest(long value)
  {
    var json = JsonSerializer.Serialize(new MetricValue("m1", DateTimeOffset.UtcNow, value), _options);

    Assert.Equal(value, JsonSerializer.Deserialize<MetricValue>(json, _options).Value);
  }

  [Fact]
  public void WriteAndReadTest()
  {
    var metricValue = new MetricValue("m1", DateTimeOffset.UtcNow, 12.5);

    var json = JsonSerializer.Serialize(metricValue, _options);
    var deserialized = JsonSerializer.Deserialize<MetricValue>(json, _options);

    Assert.Equal(metricValue.Id, deserialized.Id);
    Assert.Equal(metricValue.Timestamp, deserialized.Timestamp);
    Assert.Equal(metricValue.Value, deserialized.Value);
  }
}
