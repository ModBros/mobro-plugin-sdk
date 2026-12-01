using System.Threading.Tasks;

namespace MoBro.Plugin.SDK;

/// <summary>
/// A MoBro plugin. This interface must be implemented by a plugin in order for it to be loadable by MoBro.
/// </summary>
/// <remarks>
/// <para>
/// <b>Constructor injection.</b> The plugin must have exactly one public constructor, through which it is
/// instantiated. Each of its parameters must be one of the following services, which are then passed in:
/// <see cref="Services.IMoBroService"/>, <see cref="Services.IMoBroSettings"/>, <see cref="Services.IMoBroScheduler"/>,
/// <see cref="Services.IMoBroPersistenceManager"/>, <see cref="Services.IMoBroFileManager"/>,
/// <c>Microsoft.Extensions.Logging.ILogger</c> and <c>ILogger&lt;T&gt;</c> with the plugin's own type as <c>T</c>.
/// Several public constructors or a parameter of any other type make the plugin fail to load.
/// </para>
/// <para>
/// <b>Lifecycle.</b> After the constructor, <see cref="Init"/> and then <see cref="InitAsync"/> are called. Before the
/// plugin is stopped, <see cref="Shutdown"/> and then <see cref="ShutdownAsync"/> are called, followed by
/// <see cref="System.IDisposable.Dispose"/> if the plugin implements <see cref="System.IDisposable"/>.
/// Both the synchronous and the asynchronous variant are always called, so implementing one of them is enough.
/// </para>
/// <para>
/// <b>Settings changes.</b> When the user changes the plugin settings, the plugin instance is shut down and a new
/// instance is created with the new settings. All registered items and scheduled tasks of the previous instance are
/// removed, so the new instance starts from scratch. The injected <see cref="Services.IMoBroSettings"/> therefore
/// never change during the lifetime of an instance.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public sealed class Plugin : IMoBroPlugin
/// {
///   private readonly IMoBroService _service;
///   private readonly IMoBroScheduler _scheduler;
///
///   public Plugin(IMoBroService service, IMoBroScheduler scheduler)
///   {
///     _service = service;
///     _scheduler = scheduler;
///   }
///
///   public void Init()
///   {
///     _service.Register(MoBroItem
///       .CreateMetric()
///       .WithId("random")
///       .WithLabel("Random number")
///       .OfType(CoreMetricType.Numeric)
///       .OfNoCategory()
///       .OfNoGroup()
///       .Build());
///
///     _scheduler.Interval(
///       () => _service.UpdateMetricValue("random", Random.Shared.Next(100)),
///       TimeSpan.FromSeconds(1),
///       TimeSpan.Zero);
///   }
/// }
/// </code>
/// </example>
public interface IMoBroPlugin
{
  /// <summary>
  /// Called once upon initialization of the plugin, after the constructor and before <see cref="InitAsync"/>.
  /// Any (potentially longer running) initialization code that should be run after the constructor call should be
  /// placed here. <br/>
  /// This is a great place to put or invoke the logic to register metrics, update metric values or register scheduler
  /// functions. This way the actual business logic (creating and updating metrics) can be separated from the plugin
  /// creation (the constructor call).
  /// </summary>
  public void Init()
  {
  }

  /// <summary>
  /// Same as <see cref="Init"/>, just async. Called once after <see cref="Init"/>.
  /// </summary>
  public Task InitAsync() => Task.CompletedTask;

  /// <summary>
  /// Called once to signal the plugin that it is about to be shut down, before <see cref="ShutdownAsync"/>.
  /// Any cleanup code or action that should be run before the plugin is shut down should be placed here.
  /// </summary>
  void Shutdown()
  {
  }

  /// <summary>
  /// Same as <see cref="Shutdown"/>, just async. Called once after <see cref="Shutdown"/>.
  /// </summary>
  Task ShutdownAsync() => Task.CompletedTask;
}
