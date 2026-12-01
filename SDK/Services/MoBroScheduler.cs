using System;
using System.Collections.Specialized;
using System.Threading;
using System.Threading.Tasks;
using Ardalis.GuardClauses;
using Microsoft.Extensions.Logging;
using Quartz;

namespace MoBro.Plugin.SDK.Services;

/// <summary>
/// Implementation of <see cref="IMoBroScheduler"/> for local testing.
/// </summary>
public sealed class MoBroScheduler : IMoBroScheduler, IDisposable
{
  private const string ActionKey = "action";
  private const string ErrorKey = "error";
  private const string TokenKey = "token";
  private const string RegistrationKey = "registration";

  private readonly Action<Exception> _errorHandler;
  private readonly SemaphoreSlim _schedulerLock = new(1, 1);
  private readonly string _instanceName;
  private StandaloneSchedulerFactory? _schedulerFactory;
  private IScheduler? _scheduler;
  private readonly ILogger _logger;
  private bool _disposed;

  /// <summary>
  /// Instantiates a new MoBroScheduler
  /// </summary>
  /// <param name="logger">An instance of <see cref="ILogger"/></param>
  /// <param name="errorHandler">The error handler</param>
  public MoBroScheduler(ILogger logger, Action<Exception> errorHandler)
  {
    _logger = logger;
    _errorHandler = errorHandler;
    _instanceName = $"MoBroScheduler-{Guid.NewGuid():N}";
  }

  /// <inheritdoc />
  /// <exception cref="ObjectDisposedException">The scheduler has already been disposed.</exception>
  public void OneOff(Action action, TimeSpan delay) => OneOff(action, delay, CancellationToken.None);

  /// <inheritdoc />
  /// <exception cref="ObjectDisposedException">The scheduler has already been disposed.</exception>
  public void Interval(Action action, TimeSpan interval, TimeSpan delay) =>
    Interval(action, interval, delay, CancellationToken.None);

  /// <inheritdoc />
  /// <exception cref="ObjectDisposedException">The scheduler has already been disposed.</exception>
  public void Cron(Action action, string cron, TimeZoneInfo timeZone, TimeSpan delay) =>
    Cron(action, cron, timeZone, delay, CancellationToken.None);

  /// <inheritdoc />
  /// <exception cref="ObjectDisposedException">The scheduler has already been disposed.</exception>
  public void OneOff(Action action, TimeSpan delay, CancellationToken cancellationToken) =>
    OneOff(ToAsync(action), delay, cancellationToken);

  /// <inheritdoc />
  /// <exception cref="ObjectDisposedException">The scheduler has already been disposed.</exception>
  public void Interval(Action action, TimeSpan interval, TimeSpan delay, CancellationToken cancellationToken) =>
    Interval(ToAsync(action), interval, delay, cancellationToken);

  /// <inheritdoc />
  /// <exception cref="ObjectDisposedException">The scheduler has already been disposed.</exception>
  public void Cron(Action action, string cron, TimeZoneInfo timeZone, TimeSpan delay,
    CancellationToken cancellationToken) =>
    Cron(ToAsync(action), cron, timeZone, delay, cancellationToken);

  /// <inheritdoc />
  /// <exception cref="ObjectDisposedException">The scheduler has already been disposed.</exception>
  public void OneOff(Func<Task> action, TimeSpan delay, CancellationToken cancellationToken = default)
  {
    ObjectDisposedException.ThrowIf(_disposed, this);
    Guard.Against.Null(action);

    _logger.LogDebug("Scheduling 'one-off' job with delay of {Delay}", delay);
    var trigger = TriggerBuilder
      .Create()
      .StartAt(DateTimeOffset.UtcNow + delay)
      .Build();

    Schedule(action, trigger, cancellationToken);
  }

  /// <inheritdoc />
  /// <exception cref="ObjectDisposedException">The scheduler has already been disposed.</exception>
  public void Interval(Func<Task> action, TimeSpan interval, TimeSpan delay,
    CancellationToken cancellationToken = default)
  {
    ObjectDisposedException.ThrowIf(_disposed, this);
    Guard.Against.Null(action);
    Guard.Against.NegativeOrZero(interval);

    _logger.LogDebug("Scheduling 'interval' job for interval {Interval} with a delay of {Delay}", interval, delay);
    var trigger = TriggerBuilder
      .Create()
      .WithSimpleSchedule(scb => scb
        .WithInterval(interval)
        .RepeatForever()
        .WithMisfireInstruction(SimpleTriggerMisfireInstruction.NowWithRemainingCount)
      )
      .StartAt(DateTimeOffset.UtcNow + delay)
      .Build();

    Schedule(action, trigger, cancellationToken);
  }

  /// <inheritdoc />
  /// <exception cref="ObjectDisposedException">The scheduler has already been disposed.</exception>
  public void Cron(Func<Task> action, string cron, TimeZoneInfo timeZone, TimeSpan delay,
    CancellationToken cancellationToken = default)
  {
    ObjectDisposedException.ThrowIf(_disposed, this);
    Guard.Against.Null(action);
    Guard.Against.NullOrWhiteSpace(cron);
    Guard.Against.Null(timeZone);
    try
    {
      _ = new CronExpression(cron);
    }
    catch (FormatException e)
    {
      throw new ArgumentException($"Invalid cron expression: {cron}", nameof(cron), e);
    }

    _logger.LogDebug("Scheduling 'cron' job for {Cron} with a delay of {Delay}", cron, delay);
    var trigger = TriggerBuilder
      .Create()
      .WithCronSchedule(cron, csb => csb
        .InTimeZone(timeZone)
        .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing)
      )
      .StartAt(DateTimeOffset.UtcNow + delay)
      .Build();

    Schedule(action, trigger, cancellationToken);
  }

  /// <inheritdoc />
  public void Pause()
  {
    if (_disposed) return;
    _logger.LogDebug("Pausing scheduler");
    // standby (unlike PauseAll) also holds back jobs scheduled afterwards, so the scheduler must already exist
    EnsureStarted().GetAwaiter().GetResult();
    _scheduler?.Standby().GetAwaiter().GetResult();
  }

  /// <inheritdoc />
  public void Resume()
  {
    _logger.LogDebug("Resume scheduler");
    _scheduler?.Start().GetAwaiter().GetResult();
  }

  /// <inheritdoc />
  public void Clear()
  {
    _logger.LogDebug("Clearing scheduler");
    _scheduler?.Clear().GetAwaiter().GetResult();
  }

  private async Task EnsureStarted()
  {
    await _schedulerLock.WaitAsync();
    try
    {
      if (_scheduler != null) return;

      // each factory builds a scheduler of its own (Quartz 4), the unique name just tells the instances apart
      _schedulerFactory = QuartzSchedulerBuilder.Create()
        .UseProperties(new NameValueCollection { ["quartz.scheduler.instanceName"] = _instanceName })
        .Build();
      _scheduler = await _schedulerFactory.GetScheduler();

      // only once: a paused (standby) scheduler is started again by Resume, not by scheduling a job
      _logger.LogDebug("Starting scheduler");
      await _scheduler.Start();
    }
    finally
    {
      _schedulerLock.Release();
    }
  }

  /// <summary>
  /// Shuts down the underlying scheduler, stopping all currently scheduled jobs.
  /// Calling this method more than once has no further effect.
  /// </summary>
  public void Dispose()
  {
    if (_disposed) return;
    _disposed = true;

    _logger.LogDebug("Shutting down scheduler");
    _scheduler?.Shutdown(false).GetAwaiter().GetResult();
    _scheduler = null;
    // the factory owns the container the scheduler was built from
    _schedulerFactory?.Dispose();
    _schedulerFactory = null;
    _schedulerLock.Dispose();
  }

  private void Schedule(Func<Task> action, ITrigger trigger, CancellationToken cancellationToken)
  {
    if (cancellationToken.IsCancellationRequested) return;
    EnsureStarted().GetAwaiter().GetResult();

    var scheduler = _scheduler;
    if (scheduler is null) return;

    var job = JobFromAction(action, cancellationToken);
    // registered before scheduling, so the job can remove the registration once it won't run again
    var registration = cancellationToken.Register(() =>
    {
      _logger.LogDebug("Removing cancelled job {Job}", job.Key);
      _ = scheduler.DeleteJob(job.Key);
    });
    job.JobDataMap[RegistrationKey] = registration;

    try
    {
      scheduler.ScheduleJob(job, trigger).GetAwaiter().GetResult();
    }
    catch
    {
      registration.Dispose();
      throw;
    }

    // cancelled before the job existed, so the callback had nothing to delete
    if (cancellationToken.IsCancellationRequested) scheduler.DeleteJob(job.Key).GetAwaiter().GetResult();
  }

  private static Func<Task> ToAsync(Action action)
  {
    Guard.Against.Null(action);
    return () =>
    {
      action();
      return Task.CompletedTask;
    };
  }

  private IJobDetail JobFromAction(Func<Task> action, CancellationToken cancellationToken) => JobBuilder
    .Create<ActionJob>()
    .UsingJobData(new JobDataMap
    {
      { ActionKey, action },
      { ErrorKey, _errorHandler },
      { TokenKey, cancellationToken }
    })
    .DisallowConcurrentExecution()
    .Build();

  private class ActionJob : IJob
  {
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
      var jobData = context.JobDetail.JobDataMap;
      var token = jobData.TryGetValue(TokenKey, out var t) && t is CancellationToken ct ? ct : CancellationToken.None;
      try
      {
        if (GetObject<Func<Task>>(jobData, ActionKey) is { } action)
        {
          await Task.Run(action);
        }
      }
      // the task was stopped through its own token on purpose, which is not an error
      catch (OperationCanceledException) when (token.IsCancellationRequested)
      {
      }
      catch (Exception e)
      {
        GetObject<Action<Exception>>(jobData, ErrorKey)?.Invoke(e);
      }
      finally
      {
        // the job won't run again, so nothing is left for the cancel callback to remove
        if (context.NextFireTimeUtc is null &&
            jobData.TryGetValue(RegistrationKey, out var r) && r is CancellationTokenRegistration registration)
        {
          registration.Unregister();
        }
      }
    }

    private static T? GetObject<T>(JobDataMap jobDataMap, string key) where T : class
    {
      return jobDataMap.TryGetValue(key, out var value) && value is T typedValue ? typedValue : null;
    }
  }
}