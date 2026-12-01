using MoBro.Plugin.SDK;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Services;
using Moq;

namespace MoBro.SDK.UnitTests;

public class MoBroPluginActivatorTests
{
  private readonly IMoBroService _service = new Mock<IMoBroService>().Object;
  private int _settingsCreated;

  private Dictionary<Type, Func<object>> Services() => new()
  {
    [typeof(IMoBroService)] = () => _service,
    [typeof(IMoBroSettings)] = () =>
    {
      _settingsCreated++;
      return new Mock<IMoBroSettings>().Object;
    },
  };

  [Fact]
  public void CreatesPluginWithRequestedServicesOnlyTest()
  {
    var plugin = Assert.IsType<ServicePlugin>(MoBroPluginActivator.CreateInstance(typeof(ServicePlugin), Services()));

    Assert.Same(_service, plugin.Service);
    Assert.Equal(0, _settingsCreated);
  }

  [Theory]
  [InlineData(typeof(UnknownParameterPlugin), "'unknown'")]
  [InlineData(typeof(TwoConstructorsPlugin), "2 public constructors")]
  [InlineData(typeof(NoPublicConstructorPlugin), "0 public constructors")]
  [InlineData(typeof(AbstractPlugin), "not a non-abstract class")]
  [InlineData(typeof(string), "not a non-abstract class")]
  public void ValidateRejectsInvalidPluginTest(Type type, string message)
  {
    var e = Assert.Throws<PluginException>(() => MoBroPluginActivator.Validate(type, Services()));
    Assert.Contains(message, e.Message);
    Assert.Throws<PluginException>(() => MoBroPluginActivator.CreateInstance(type, Services()));
  }

  [Fact]
  public void ValidateDoesNotCreateServicesTest()
  {
    MoBroPluginActivator.Validate(typeof(SettingsPlugin), Services());

    Assert.Equal(0, _settingsCreated);
  }

  [Fact]
  public void ConstructorExceptionIsNotWrappedTest()
  {
    Assert.Throws<InvalidOperationException>(() =>
      MoBroPluginActivator.CreateInstance(typeof(ThrowingPlugin), Services()));
  }

  private sealed class ServicePlugin(IMoBroService service) : IMoBroPlugin
  {
    public IMoBroService Service { get; } = service;
  }

  private sealed class SettingsPlugin(IMoBroSettings settings) : IMoBroPlugin
  {
    public IMoBroSettings Settings { get; } = settings;
  }

  private sealed class UnknownParameterPlugin(IMoBroService service, string unknown) : IMoBroPlugin
  {
    public object[] Args { get; } = [service, unknown];
  }

  private sealed class TwoConstructorsPlugin : IMoBroPlugin
  {
    public TwoConstructorsPlugin()
    {
    }

    public TwoConstructorsPlugin(IMoBroService service)
    {
    }
  }

  private sealed class NoPublicConstructorPlugin : IMoBroPlugin
  {
    private NoPublicConstructorPlugin()
    {
    }
  }

  private abstract class AbstractPlugin : IMoBroPlugin;

  private sealed class ThrowingPlugin : IMoBroPlugin
  {
    public ThrowingPlugin() => throw new InvalidOperationException("constructor failed");
  }
}
