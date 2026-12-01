using Microsoft.Extensions.Logging;
using MoBro.Plugin.SDK;
using MoBro.Plugin.SDK.Builders;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Models.Metrics;
using MoBro.Plugin.SDK.Services;
using Moq;

namespace MoBro.SDK.UnitTests;

public class MoBroPluginWrapperTests : IDisposable
{
  private readonly string _storageDir;
  private readonly Mock<ILogger> _logger = new();

  public MoBroPluginWrapperTests()
  {
    _storageDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
  }

  [Fact]
  public void InitsPluginAndRegistersItemsTest()
  {
    using var wrapper = Build<TestPlugin>();

    var plugin = Assert.IsType<TestPlugin>(wrapper.GetPlugin());
    Assert.True(plugin.Initialized);
    Assert.True(plugin.InitializedAsync);
    Assert.Single(wrapper.GetRegisteredItems<Metric>());
    Assert.Equal(3, wrapper.GetRegisteredItems().Count());
  }

  [Fact]
  public void InjectsAllServicesTest()
  {
    using var wrapper = Build<InjectionPlugin>();

    var plugin = Assert.IsType<InjectionPlugin>(wrapper.GetPlugin());
    Assert.NotNull(plugin.Service);
    Assert.NotNull(plugin.Settings);
    Assert.NotNull(plugin.Scheduler);
    Assert.NotNull(plugin.PersistenceManager);
    Assert.NotNull(plugin.FileManager);
    Assert.NotNull(plugin.Logger);
  }

  [Fact]
  public void InjectsTypedLoggerWritingToTheWrapperLoggerTest()
  {
    _logger.Setup(l => l.IsEnabled(LogLevel.Warning)).Returns(true);
    using var wrapper = Build<TypedLoggerPlugin>();

    var plugin = Assert.IsType<TypedLoggerPlugin>(wrapper.GetPlugin());
    Assert.True(plugin.Logger.IsEnabled(LogLevel.Warning));
    _logger.Verify(l => l.IsEnabled(LogLevel.Warning));
  }

  [Fact]
  public void TypedLoggerOfAnotherTypeThrowsTest()
  {
    Assert.Throws<PluginException>(() => Build<OtherTypedLoggerPlugin>());
  }

  [Fact]
  public void UnknownConstructorParameterThrowsTest()
  {
    Assert.Throws<PluginException>(() => Build<InvalidConstructorPlugin>());
  }

  [Fact]
  public void ExceptionInInitIsPropagatedTest()
  {
    Assert.Throws<InvalidOperationException>(() => Build<FailingPlugin>());
  }

  [Fact]
  public void ApplySettingsRecreatesPluginTest()
  {
    using var wrapper = MoBroPluginBuilder.Create<SettingsPlugin>()
      .WithLogger(_logger.Object)
      .WithStorageDirectory(_storageDir)
      .WithSetting("label", "first")
      .Build();

    var firstInstance = wrapper.GetPlugin();
    Assert.Equal("first", wrapper.GetRegisteredItems<Metric>().Single().Label);

    wrapper.ApplySettings(new Dictionary<string, string> { { "label", "second" } });

    Assert.NotSame(firstInstance, wrapper.GetPlugin());
    // the previous registration is cleared, so exactly one metric remains
    Assert.Equal("second", wrapper.GetRegisteredItems<Metric>().Single().Label);
  }

  [Fact]
  public void InvokeActionTest()
  {
    using var wrapper = Build<TestPlugin>();
    var plugin = (TestPlugin)wrapper.GetPlugin()!;

    wrapper.InvokeAction("action1", new Dictionary<string, string> { { "arg", "value" } });

    Assert.Equal("value", plugin.InvokedWith);
  }

  [Fact]
  public void InvokeUnknownActionThrowsTest()
  {
    using var wrapper = Build<TestPlugin>();

    Assert.Throws<ArgumentException>(() => wrapper.InvokeAction("unknown"));
    Assert.Null(((TestPlugin)wrapper.GetPlugin()!).InvokedWith);
  }

  [Fact]
  public async Task DisposeShutsDownPluginAndSchedulerTest()
  {
    var wrapper = Build<SchedulingPlugin>();
    var plugin = (SchedulingPlugin)wrapper.GetPlugin()!;

    await Task.Delay(300);
    Assert.True(plugin.Ticks > 0);

    wrapper.Dispose();

    Assert.True(plugin.ShutDown);
    Assert.True(plugin.ShutDownAsync);
    Assert.True(plugin.Disposed);

    // no further jobs may fire after the wrapper has been disposed
    var ticksAfterDispose = plugin.Ticks;
    await Task.Delay(300);
    Assert.Equal(ticksAfterDispose, plugin.Ticks);
  }

  [Fact]
  public void DisposeIsIdempotentTest()
  {
    var wrapper = Build<SchedulingPlugin>();
    var plugin = (SchedulingPlugin)wrapper.GetPlugin()!;

    wrapper.Dispose();
    wrapper.Dispose();

    Assert.Equal(1, plugin.ShutDownCount);
    Assert.Equal(1, plugin.ShutDownAsyncCount);
    Assert.Equal(1, plugin.DisposedCount);
  }

  [Fact]
  public void ApplySettingsAfterDisposeThrowsTest()
  {
    var wrapper = Build<SchedulingPlugin>();

    wrapper.Dispose();

    Assert.Throws<ObjectDisposedException>(() => wrapper.ApplySettings(new Dictionary<string, string>()));
  }

  [Fact]
  public void ApplySettingsReusesPersistenceAndFileManagerTest()
  {
    using var wrapper = Build<InjectionPlugin>();

    var first = Assert.IsType<InjectionPlugin>(wrapper.GetPlugin());

    wrapper.ApplySettings(new Dictionary<string, string>());

    var second = Assert.IsType<InjectionPlugin>(wrapper.GetPlugin());
    Assert.NotSame(first, second);
    Assert.Same(first.PersistenceManager, second.PersistenceManager);
    Assert.Same(first.FileManager, second.FileManager);
  }

  [Fact]
  public void FailedApplySettingsDropsDisposedPluginTest()
  {
    var wrapper = Build<FailOnSettingPlugin>();
    var first = Assert.IsType<FailOnSettingPlugin>(wrapper.GetPlugin());

    Assert.Throws<InvalidOperationException>(() =>
      wrapper.ApplySettings(new Dictionary<string, string> { { "fail", "true" } }));

    Assert.Equal(1, first.ShutdownCalls);
    Assert.True(first.Disposed);
    Assert.Null(wrapper.GetPlugin());

    // not shut down a second time
    wrapper.Dispose();
    Assert.Equal(1, first.ShutdownCalls);
  }

  [Fact]
  public void FailingShutdownDoesNotBlockLaterApplySettingsTest()
  {
    var wrapper = Build<FailingShutdownPlugin>();
    var first = Assert.IsType<FailingShutdownPlugin>(wrapper.GetPlugin());

    Assert.Throws<InvalidOperationException>(() => wrapper.ApplySettings(new Dictionary<string, string>()));
    Assert.True(first.Disposed);
    Assert.Empty(wrapper.GetRegisteredItems());

    wrapper.ApplySettings(new Dictionary<string, string>());
    Assert.NotSame(first, wrapper.GetPlugin());
  }

  [Fact]
  public void StorageDirectoryMustBeSetTest()
  {
    Assert.Throws<ArgumentNullException>(() => MoBroPluginBuilder.Create<FailingShutdownPlugin>().WithStorageDirectory(null!));
    Assert.Throws<ArgumentException>(() => MoBroPluginBuilder.Create<FailingShutdownPlugin>().WithStorageDirectory(" "));
  }

  [Fact]
  public async Task FailingScheduledJobStopsAllJobsTest()
  {
    using var wrapper = Build<InjectionPlugin>();
    var scheduler = Assert.IsType<InjectionPlugin>(wrapper.GetPlugin()).Scheduler;
    var failingCalls = 0;
    var otherCalls = 0;

    scheduler.Interval(() =>
    {
      Interlocked.Increment(ref failingCalls);
      throw new InvalidOperationException("job failed");
    }, TimeSpan.FromMilliseconds(50), TimeSpan.Zero);
    scheduler.Interval(() => Interlocked.Increment(ref otherCalls), TimeSpan.FromMilliseconds(50),
      TimeSpan.FromMilliseconds(100));

    await Task.Delay(400);
    Assert.Equal(1, Volatile.Read(ref failingCalls));
    Assert.Equal(0, Volatile.Read(ref otherCalls));
  }

  [Fact]
  public async Task ApplySettingsResumesPausedSchedulerTest()
  {
    using var wrapper = Build<InjectionPlugin>();
    Assert.IsType<InjectionPlugin>(wrapper.GetPlugin()).Scheduler.Pause();

    wrapper.ApplySettings(new Dictionary<string, string>());
    var calls = 0;
    Assert.IsType<InjectionPlugin>(wrapper.GetPlugin()).Scheduler
      .OneOff(() => Interlocked.Increment(ref calls), TimeSpan.Zero);

    await Task.Delay(300);
    Assert.Equal(1, Volatile.Read(ref calls));
  }

  [Fact]
  public void FilesAndPersistedDataSurviveRestartTest()
  {
    using (var wrapper = Build<InjectionPlugin>())
    {
      var plugin = Assert.IsType<InjectionPlugin>(wrapper.GetPlugin());
      plugin.FileManager.WriteText("file.txt", "content");
      plugin.PersistenceManager.Put("key", "value");
    }

    using var restarted = Build<InjectionPlugin>();
    var restartedPlugin = Assert.IsType<InjectionPlugin>(restarted.GetPlugin());
    Assert.Equal("content", restartedPlugin.FileManager.ReadText("file.txt"));
    Assert.Equal("value", restartedPlugin.PersistenceManager.Get<string>("key"));
  }

  private MoBroPluginWrapper Build<T>() where T : IMoBroPlugin => MoBroPluginBuilder.Create<T>()
    .WithLogger(_logger.Object)
    .WithStorageDirectory(_storageDir)
    .Build();

  public void Dispose()
  {
    if (Directory.Exists(_storageDir)) Directory.Delete(_storageDir, true);
  }

  private sealed class TestPlugin : IMoBroPlugin
  {
    private readonly IMoBroService _service;

    public bool Initialized { get; private set; }
    public bool InitializedAsync { get; private set; }
    public string? InvokedWith { get; private set; }

    public TestPlugin(IMoBroService service)
    {
      _service = service;
    }

    public void Init()
    {
      _service.Register(MoBroItem.CreateCategory()
        .WithId("cat1")
        .WithLabel("category")
        .Build());
      _service.Register(MoBroItem.CreateMetric()
        .WithId("m1")
        .WithLabel("metric")
        .OfType(CoreMetricType.Numeric)
        .OfCategory("cat1")
        .OfNoGroup()
        .AsDynamicValue()
        .Build());
      _service.Register(MoBroItem.CreateAction()
        .WithId("action1")
        .WithLabel("action")
        .OfCategory("cat1")
        .OfNoGroup()
        .WithNoMetric()
        .WithHandler(s => { InvokedWith = s.GetValue("arg", "none"); })
        .Build());
      Initialized = true;
    }

    public Task InitAsync()
    {
      InitializedAsync = true;
      return Task.CompletedTask;
    }
  }

  private sealed class FailingShutdownPlugin(IMoBroService service) : IMoBroPlugin, IDisposable
  {
    public bool Disposed { get; private set; }

    public void Init() => service.Register(MoBroItem.CreateCategory().WithId("c1").WithLabel("label").Build());

    public void Shutdown() => throw new InvalidOperationException("shutdown failed");

    public void Dispose() => Disposed = true;
  }

  private sealed class FailOnSettingPlugin : IMoBroPlugin, IDisposable
  {
    public bool Disposed { get; private set; }
    public int ShutdownCalls { get; private set; }

    public FailOnSettingPlugin(IMoBroSettings settings)
    {
      if (settings.GetValue("fail", false)) throw new InvalidOperationException("construction failed");
    }

    public void Shutdown() => ShutdownCalls++;

    public void Dispose() => Disposed = true;
  }

  private sealed class InjectionPlugin(
    IMoBroService service,
    IMoBroSettings settings,
    IMoBroScheduler scheduler,
    IMoBroPersistenceManager persistenceManager,
    IMoBroFileManager fileManager,
    ILogger logger
  ) : IMoBroPlugin
  {
    public IMoBroService Service { get; } = service;
    public IMoBroSettings Settings { get; } = settings;
    public IMoBroScheduler Scheduler { get; } = scheduler;
    public IMoBroPersistenceManager PersistenceManager { get; } = persistenceManager;
    public IMoBroFileManager FileManager { get; } = fileManager;
    public ILogger Logger { get; } = logger;
  }

  private sealed class TypedLoggerPlugin(ILogger<TypedLoggerPlugin> logger) : IMoBroPlugin
  {
    public ILogger<TypedLoggerPlugin> Logger { get; } = logger;
  }

  private sealed class OtherTypedLoggerPlugin(ILogger<TypedLoggerPlugin> logger) : IMoBroPlugin
  {
    public ILogger Logger { get; } = logger;
  }

  private sealed class InvalidConstructorPlugin(string unknown) : IMoBroPlugin
  {
    public string Unknown { get; } = unknown;
  }

  private sealed class FailingPlugin : IMoBroPlugin
  {
    public void Init() => throw new InvalidOperationException("init failed");
  }

  private sealed class SettingsPlugin(IMoBroService service, IMoBroSettings settings) : IMoBroPlugin
  {
    public void Init()
    {
      service.Register(MoBroItem.CreateMetric()
        .WithId("m1")
        .WithLabel(settings.GetValue("label", "default"))
        .OfType(CoreMetricType.Numeric)
        .OfCategory(CoreCategory.Miscellaneous)
        .OfNoGroup()
        .AsDynamicValue()
        .Build());
    }
  }

  private sealed class SchedulingPlugin : IMoBroPlugin, IDisposable
  {
    private int _ticks;

    public int Ticks => _ticks;
    public bool ShutDown => ShutDownCount > 0;
    public bool ShutDownAsync => ShutDownAsyncCount > 0;
    public bool Disposed => DisposedCount > 0;
    public int ShutDownCount { get; private set; }
    public int ShutDownAsyncCount { get; private set; }
    public int DisposedCount { get; private set; }

    public SchedulingPlugin(IMoBroScheduler scheduler)
    {
      scheduler.Interval(() => Interlocked.Increment(ref _ticks), TimeSpan.FromMilliseconds(50), TimeSpan.Zero);
    }

    public void Shutdown() => ShutDownCount++;

    public Task ShutdownAsync()
    {
      ShutDownAsyncCount++;
      return Task.CompletedTask;
    }

    public void Dispose() => DisposedCount++;
  }
}
