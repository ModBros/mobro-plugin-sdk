using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Services;

namespace MoBro.SDK.UnitTests;

public class MoBroSettingsTests
{
  private readonly MoBroSettings _settings = new(new Dictionary<string, string>
  {
    { "string", "text" },
    { "int", "42" },
    { "bool", "true" },
    { "double", "13.37" }
  });

  [Fact]
  public void GetValueTest()
  {
    Assert.Equal("text", _settings.GetValue<string>("string"));
    Assert.Equal(42, _settings.GetValue<int>("int"));
    Assert.True(_settings.GetValue<bool>("bool"));
    Assert.Equal(13.37, _settings.GetValue<double>("double"));
  }

  [Fact]
  public void GetValueOfMissingKeyThrowsTest()
  {
    Assert.Throws<PluginSettingsException>(() => _settings.GetValue<string>("missing"));
  }

  [Fact]
  public void GetValueOfUnsupportedTypeThrowsTest()
  {
    Assert.Throws<PluginSettingsException>(() => _settings.GetValue<DateTime>("string"));
  }

  [Fact]
  public void GetValueWithDefaultTest()
  {
    Assert.Equal("text", _settings.GetValue("string", "default"));
    Assert.Equal("default", _settings.GetValue("missing", "default"));
    Assert.Equal(-1, _settings.GetValue("missing", -1));
  }

  [Fact]
  public void TryGetValueTest()
  {
    Assert.True(_settings.TryGetValue<int>("int", out var intValue));
    Assert.Equal(42, intValue);

    Assert.False(_settings.TryGetValue<string>("missing", out var missingValue));
    Assert.Null(missingValue);
  }

  [Fact]
  public void EmptySettingsTest()
  {
    var empty = new MoBroSettings();

    Assert.False(empty.TryGetValue<string>("key", out _));
    Assert.Equal("default", empty.GetValue("key", "default"));
    Assert.Throws<PluginSettingsException>(() => empty.GetValue<string>("key"));
  }

  [Fact]
  public void NullOrEmptyKeyThrowsTest()
  {
    Assert.Throws<ArgumentNullException>(() => _settings.GetValue<string>(null!));
    Assert.Throws<ArgumentException>(() => _settings.GetValue<string>(""));
    Assert.Throws<ArgumentException>(() => _settings.GetValue("", "default"));
    Assert.Throws<ArgumentException>(() => _settings.TryGetValue<string>("", out _));
  }

  [Fact]
  public void GetValueOfUnparsableValueThrowsPluginSettingsExceptionTest()
  {
    Assert.Throws<PluginSettingsException>(() => _settings.GetValue<int>("string"));
    Assert.Throws<PluginSettingsException>(() => _settings.GetValue<bool>("string"));
    Assert.Throws<PluginSettingsException>(() => _settings.GetValue<double>("string"));
  }

  [Fact]
  public void GetValueWithDefaultOfUnparsableValueThrowsPluginSettingsExceptionTest()
  {
    Assert.Throws<PluginSettingsException>(() => _settings.GetValue("string", 5));
  }

  [Fact]
  public void TryGetValueOfUnparsableValueReturnsFalseTest()
  {
    Assert.False(_settings.TryGetValue<int>("string", out var intValue));
    Assert.Equal(default, intValue);

    Assert.False(_settings.TryGetValue<bool>("string", out var boolValue));
    Assert.Equal(default, boolValue);

    Assert.False(_settings.TryGetValue<double>("string", out var doubleValue));
    Assert.Equal(default, doubleValue);
  }

  [Fact]
  public void TryGetValueOfUnsupportedTypeThrowsTest()
  {
    Assert.Throws<PluginSettingsException>(() => _settings.TryGetValue<DateTime>("string", out _));
  }

  [Fact]
  public void IntIsParsedCultureInvariantTest()
  {
    var settings = new MoBroSettings(new Dictionary<string, string> { { "int", "1234" } });

    Assert.Equal(1234, settings.GetValue<int>("int"));
    Assert.True(settings.TryGetValue<int>("int", out _));
  }

  [Fact]
  public void DoubleIsParsedCultureInvariantTest()
  {
    var settings = new MoBroSettings(new Dictionary<string, string> { { "double", "1234.5" } });

    Assert.Equal(1234.5, settings.GetValue<double>("double"));
  }
}
