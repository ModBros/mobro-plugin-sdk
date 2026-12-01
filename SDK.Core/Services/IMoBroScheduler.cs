using System;
using System.Threading;
using System.Threading.Tasks;

namespace MoBro.Plugin.SDK.Services;

/// <summary>
/// Scheduler that can be used for recurring tasks (e.g. polling sensor values).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Tasks run on a thread pool thread, not on the thread that scheduled them.</item>
/// <item>A recurring task never overlaps with its own previous execution. If an execution takes longer than the
/// interval, the next execution starts once the previous one has finished.</item>
/// <item><b>An exception thrown by a task is treated as an unrecoverable plugin error</b>
/// (see <see cref="IMoBroService.Error(Exception)"/>): all scheduled tasks are removed and the plugin is terminated.
/// Catch and handle any exception that should not stop the plugin within the task itself. Only an
/// <see cref="OperationCanceledException"/> thrown after the task's own cancellation token was cancelled is no error,
/// it just ends that execution.</item>
/// </list>
/// </remarks>
public interface IMoBroScheduler
{
  /// <summary>
  /// Schedules a one-off task that will only be called once.
  /// </summary>
  /// <param name="action">The action to execute</param>
  /// <param name="delay">The delay before the execution</param>
  /// <exception cref="ArgumentNullException">The action is null.</exception>
  void OneOff(Action action, TimeSpan delay);

  /// <summary>
  /// Schedules a recurring task that will be called in the given interval.
  /// </summary>
  /// <param name="action">The action to execute</param>
  /// <param name="interval">The interval</param>
  /// <param name="delay">The delay before the first execution</param>
  /// <exception cref="ArgumentNullException">The action is null.</exception>
  /// <exception cref="ArgumentException">The interval is zero or negative.</exception>
  void Interval(Action action, TimeSpan interval, TimeSpan delay);

  /// <summary>
  /// Schedules a recurring task based on a cron string.
  /// The cron string uses the <a href="https://www.quartz-scheduler.net/documentation/quartz-3.x/how-tos/crontrigger.html">Quartz cron format</a>,
  /// which starts with a seconds field (6 or 7 fields, e.g. <c>0 */5 * * * ?</c> for every 5 minutes) unlike the
  /// 5 field Unix cron format.
  /// </summary>
  /// <param name="action">The action to execute</param>
  /// <param name="cron">The cron string</param>
  /// <param name="timeZone">The timezone</param>
  /// <param name="delay">The delay before the cron task is activated</param>
  /// <exception cref="ArgumentNullException">The action, the cron string or the timezone is null.</exception>
  /// <exception cref="ArgumentException">The cron string is not a valid cron expression.</exception>
  void Cron(Action action, string cron, TimeZoneInfo timeZone, TimeSpan delay);

  /// <summary>
  /// Schedules a one-off task that will only be called once.
  /// </summary>
  /// <param name="action">The action to execute</param>
  /// <param name="delay">The delay before the execution</param>
  /// <param name="cancellationToken">Cancelling the token removes the task from the scheduler. An execution that
  /// is already running is not interrupted.</param>
  /// <exception cref="ArgumentNullException">The action is null.</exception>
  void OneOff(Action action, TimeSpan delay, CancellationToken cancellationToken);

  /// <summary>
  /// Schedules a recurring task that will be called in the given interval.
  /// </summary>
  /// <param name="action">The action to execute</param>
  /// <param name="interval">The interval</param>
  /// <param name="delay">The delay before the first execution</param>
  /// <param name="cancellationToken">Cancelling the token removes the task from the scheduler. An execution that
  /// is already running is not interrupted.</param>
  /// <exception cref="ArgumentNullException">The action is null.</exception>
  /// <exception cref="ArgumentException">The interval is zero or negative.</exception>
  void Interval(Action action, TimeSpan interval, TimeSpan delay, CancellationToken cancellationToken);

  /// <summary>
  /// Schedules a recurring task based on a cron string.
  /// See <see cref="Cron(Action, string, TimeZoneInfo, TimeSpan)"/> for the cron format.
  /// </summary>
  /// <param name="action">The action to execute</param>
  /// <param name="cron">The cron string</param>
  /// <param name="timeZone">The timezone</param>
  /// <param name="delay">The delay before the cron task is activated</param>
  /// <param name="cancellationToken">Cancelling the token removes the task from the scheduler. An execution that
  /// is already running is not interrupted.</param>
  /// <exception cref="ArgumentNullException">The action, the cron string or the timezone is null.</exception>
  /// <exception cref="ArgumentException">The cron string is not a valid cron expression.</exception>
  void Cron(Action action, string cron, TimeZoneInfo timeZone, TimeSpan delay, CancellationToken cancellationToken);

  /// <summary>
  /// Schedules an asynchronous one-off task that will only be called once.
  /// </summary>
  /// <param name="action">The asynchronous action to execute</param>
  /// <param name="delay">The delay before the execution</param>
  /// <param name="cancellationToken">Cancelling the token removes the task from the scheduler. An execution that
  /// is already running is not interrupted.</param>
  /// <exception cref="ArgumentNullException">The action is null.</exception>
  void OneOff(Func<Task> action, TimeSpan delay, CancellationToken cancellationToken = default);

  /// <summary>
  /// Schedules an asynchronous recurring task that will be called in the given interval.
  /// The returned task is awaited, so a recurring task never overlaps with its own previous execution.
  /// </summary>
  /// <param name="action">The asynchronous action to execute</param>
  /// <param name="interval">The interval</param>
  /// <param name="delay">The delay before the first execution</param>
  /// <param name="cancellationToken">Cancelling the token removes the task from the scheduler. An execution that
  /// is already running is not interrupted.</param>
  /// <exception cref="ArgumentNullException">The action is null.</exception>
  /// <exception cref="ArgumentException">The interval is zero or negative.</exception>
  void Interval(Func<Task> action, TimeSpan interval, TimeSpan delay, CancellationToken cancellationToken = default);

  /// <summary>
  /// Schedules an asynchronous recurring task based on a cron string.
  /// See <see cref="Cron(Action, string, TimeZoneInfo, TimeSpan)"/> for the cron format.
  /// The returned task is awaited, so a recurring task never overlaps with its own previous execution.
  /// </summary>
  /// <param name="action">The asynchronous action to execute</param>
  /// <param name="cron">The cron string</param>
  /// <param name="timeZone">The timezone</param>
  /// <param name="delay">The delay before the cron task is activated</param>
  /// <param name="cancellationToken">Cancelling the token removes the task from the scheduler. An execution that
  /// is already running is not interrupted.</param>
  /// <exception cref="ArgumentNullException">The action, the cron string or the timezone is null.</exception>
  /// <exception cref="ArgumentException">The cron string is not a valid cron expression.</exception>
  void Cron(Func<Task> action, string cron, TimeZoneInfo timeZone, TimeSpan delay,
    CancellationToken cancellationToken = default);

  /// <summary>
  /// Temporarily pauses all scheduled tasks, including tasks scheduled while paused.
  /// </summary>
  public void Pause();

  /// <summary>
  /// Resumes all previously paused scheduled tasks.
  /// </summary>
  public void Resume();

  /// <summary>
  /// Clears all currently scheduled tasks from the scheduler.
  /// </summary>
  public void Clear();
}
