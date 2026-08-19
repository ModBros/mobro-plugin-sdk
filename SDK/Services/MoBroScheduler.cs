using System;
using System.Collections.Specialized;
using System.Threading;
using System.Threading.Tasks;
using Ardalis.GuardClauses;
using Microsoft.Extensions.Logging;
using Quartz;
using Quartz.Impl;

namespace MoBro.Plugin.SDK.Services;

/// <summary>
/// Implementation of <see cref="IMoBroScheduler"/> for local testing.
/// </summary>
public sealed class MoBroScheduler : IMoBroScheduler, IDisposable
{
  private const string ActionKey = "action";
  private const string ErrorKey = "error";

  private readonly Action<Exception> _errorHandler;
  private readonly SemaphoreSlim _schedulerLock = new(1, 1);
  private readonly string _instanceName;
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
  public void OneOff(Action action, TimeSpan delay)
  {
    ObjectDisposedException.ThrowIf(_disposed, this);
    Guard.Against.Null(action);
    Guard.Against.Null(delay);

    _logger.LogDebug("Scheduling 'one-off' job with delay of {Delay}", delay);
    EnsureStarted().GetAwaiter().GetResult();

    var job = JobFromAction(action);
    var trigger = TriggerBuilder
      .Create()
      .StartAt(DateTimeOffset.UtcNow + delay)
      .Build();

    _scheduler?.ScheduleJob(job, trigger);
  }

  /// <inheritdoc />
  /// <exception cref="ObjectDisposedException">The scheduler has already been disposed.</exception>
  public void Interval(Action action, TimeSpan interval, TimeSpan delay)
  {
    ObjectDisposedException.ThrowIf(_disposed, this);
    Guard.Against.Null(action);
    Guard.Against.Null(interval);
    Guard.Against.Null(delay);

    _logger.LogDebug("Scheduling 'interval' job for interval {Interval} with a delay of {Delay}", interval, delay);
    EnsureStarted().GetAwaiter().GetResult();

    var job = JobFromAction(action);
    var trigger = TriggerBuilder
      .Create()
      .WithSimpleSchedule(scb => scb
        .WithInterval(interval)
        .RepeatForever()
        .WithMisfireHandlingInstructionNowWithRemainingCount()
      )
      .StartAt(DateTimeOffset.UtcNow + delay)
      .Build();

    _scheduler?.ScheduleJob(job, trigger);
  }

  /// <inheritdoc />
  /// <exception cref="ObjectDisposedException">The scheduler has already been disposed.</exception>
  public void Cron(Action action, string cron, TimeZoneInfo timeZone, TimeSpan delay)
  {
    ObjectDisposedException.ThrowIf(_disposed, this);
    Guard.Against.Null(action);
    Guard.Against.NullOrWhiteSpace(cron);
    Guard.Against.Null(timeZone);
    Guard.Against.Null(delay);

    _logger.LogDebug("Scheduling 'cron' job for {Cron} with a delay of {Delay}", cron, delay);
    EnsureStarted().GetAwaiter().GetResult();

    var job = JobFromAction(action);
    var trigger = TriggerBuilder
      .Create()
      .WithCronSchedule(cron, csb => csb
        .InTimeZone(timeZone)
        .WithMisfireHandlingInstructionDoNothing()
      )
      .StartAt(DateTimeOffset.UtcNow + delay)
      .Build();

    _scheduler?.ScheduleJob(job, trigger);
  }

  /// <inheritdoc />
  public void Pause()
  {
    _logger.LogDebug("Pausing scheduler");
    _scheduler?.PauseAll();
  }

  /// <inheritdoc />
  public void Resume()
  {
    _logger.LogDebug("Resume scheduler");
    _scheduler?.ResumeAll();
  }

  /// <inheritdoc />
  public void Clear()
  {
    _logger.LogDebug("Clearing scheduler");
    _scheduler?.Clear();
  }

  private async Task EnsureStarted()
  {
    await _schedulerLock.WaitAsync();
    try
    {
      // a unique instance name is required, since the default one is shared process wide
      _scheduler ??= await new StdSchedulerFactory(new NameValueCollection
      {
        ["quartz.scheduler.instanceName"] = _instanceName
      }).GetScheduler();

      if (!_scheduler.IsStarted)
      {
        _logger.LogDebug("Starting scheduler");
        await _scheduler.Start();
      }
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
    _schedulerLock.Dispose();
  }

  private IJobDetail JobFromAction(Action action) => JobBuilder
    .Create<ActionJob>()
    .UsingJobData(new JobDataMap
    {
      { ActionKey, action },
      { ErrorKey, _errorHandler }
    })
    .DisallowConcurrentExecution()
    .Build();

  private class ActionJob : IJob
  {
    public Task Execute(IJobExecutionContext context) => Task.Run(() =>
    {
      var jobData = context.JobDetail.JobDataMap;
      try
      {
        GetObject<Action>(jobData, ActionKey)?.Invoke();
      }
      catch (Exception e)
      {
        GetObject<Action<Exception>>(jobData, ErrorKey)?.Invoke(e);
      }
    });

    private static T? GetObject<T>(JobDataMap jobDataMap, string key) where T : class
    {
      return jobDataMap.TryGetValue(key, out var value) && value is T typedValue ? typedValue : null;
    }
  }
}