using Microsoft.Extensions.Logging;
using MoBro.Plugin.SDK.Services;

namespace MoBro.SDK.UnitTests;

using Moq;
using Xunit;

public class MoBroSchedulerTests
{
  private readonly Mock<ILogger> _logger;

  public MoBroSchedulerTests()
  {
    _logger = new Mock<ILogger>();
  }

  [Fact]
  public async Task OneOff_CallsActionAfterDelay()
  {
    var wasCalled = false;
    var action = () => { wasCalled = true; };
    var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.OneOff(action, TimeSpan.Zero);

    await Task.Delay(100);
    Assert.True(wasCalled);
  }

  [Fact]
  public async Task Interval_CallsActionAtIntervals()
  {
    var callCount = 0;
    var action = () => { callCount++; };
    var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.Interval(action, TimeSpan.FromMilliseconds(100), TimeSpan.Zero);

    await Task.Delay(500);
    Assert.True(callCount > 1);
  }


  [Fact]
  public async Task SchedulersAreIndependentOfEachOther()
  {
    var callCount = 0;
    using var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));
    using var otherScheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.Interval(() => Interlocked.Increment(ref callCount), TimeSpan.FromMilliseconds(50), TimeSpan.Zero);
    otherScheduler.Interval(() => { }, TimeSpan.FromMilliseconds(50), TimeSpan.Zero);

    await Task.Delay(200);
    Assert.True(callCount > 0);

    // clearing one scheduler must not affect the jobs of the other one
    otherScheduler.Clear();
    var countAfterClear = Volatile.Read(ref callCount);

    await Task.Delay(300);
    Assert.True(Volatile.Read(ref callCount) > countAfterClear);
  }

  [Fact]
  public async Task DisposeStopsScheduledJobs()
  {
    var callCount = 0;
    var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.Interval(() => Interlocked.Increment(ref callCount), TimeSpan.FromMilliseconds(50), TimeSpan.Zero);

    await Task.Delay(200);
    Assert.True(callCount > 0);

    scheduler.Dispose();
    var countAfterDispose = Volatile.Read(ref callCount);

    await Task.Delay(300);
    Assert.Equal(countAfterDispose, Volatile.Read(ref callCount));
  }

  [Fact]
  public void DisposeIsIdempotent()
  {
    var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.OneOff(() => { }, TimeSpan.FromMinutes(1));

    scheduler.Dispose();
    scheduler.Dispose();
  }

  [Fact]
  public void SchedulingAfterDisposeThrowsObjectDisposedException()
  {
    var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.OneOff(() => { }, TimeSpan.FromMinutes(1));
    scheduler.Dispose();

    Assert.Throws<ObjectDisposedException>(() => scheduler.OneOff(() => { }, TimeSpan.Zero));
    Assert.Throws<ObjectDisposedException>(() => scheduler.Interval(() => { }, TimeSpan.FromSeconds(1), TimeSpan.Zero));
    Assert.Throws<ObjectDisposedException>(() => scheduler.Cron(() => { }, "0 * * * * ?", TimeZoneInfo.Utc, TimeSpan.Zero));
  }

  [Fact]
  public async Task ErrorHandlerIsCalledOnFailingJob()
  {
    Exception? handled = null;
    using var scheduler = new MoBroScheduler(_logger.Object, e => handled = e);

    scheduler.OneOff(() => throw new InvalidOperationException("job failed"), TimeSpan.Zero);

    await Task.Delay(300);
    Assert.IsType<InvalidOperationException>(handled);
    Assert.Equal("job failed", handled.Message);
  }

  [Fact]
  public void NullActionThrows()
  {
    using var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    Assert.Throws<ArgumentNullException>(() => scheduler.OneOff(null!, TimeSpan.Zero));
    Assert.Throws<ArgumentNullException>(() => scheduler.Interval(null!, TimeSpan.FromSeconds(1), TimeSpan.Zero));
  }

  [Fact]
  public async Task AsyncOneOff_AwaitsActionAndReportsErrors()
  {
    var completed = false;
    Exception? handled = null;
    using var scheduler = new MoBroScheduler(_logger.Object, e => handled = e);

    scheduler.OneOff(async () =>
    {
      await Task.Delay(50);
      completed = true;
    }, TimeSpan.Zero);
    scheduler.OneOff(async () =>
    {
      await Task.Yield();
      throw new InvalidOperationException("async job failed");
    }, TimeSpan.Zero);

    await Task.Delay(300);
    Assert.True(completed);
    Assert.IsType<InvalidOperationException>(handled);
  }

  [Fact]
  public async Task AsyncInterval_DoesNotOverlap()
  {
    var running = 0;
    var maxRunning = 0;
    using var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.Interval(async () =>
    {
      var now = Interlocked.Increment(ref running);
      InterlockedMax(ref maxRunning, now);
      await Task.Delay(100);
      Interlocked.Decrement(ref running);
    }, TimeSpan.FromMilliseconds(20), TimeSpan.Zero);

    await Task.Delay(400);
    Assert.Equal(1, Volatile.Read(ref maxRunning));
  }

  [Fact]
  public async Task CancellingTokenRemovesOnlyThatJob()
  {
    var cancelledCount = 0;
    var asyncCancelledCount = 0;
    var otherCount = 0;
    using var cts = new CancellationTokenSource();
    using var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.Interval(() => Interlocked.Increment(ref cancelledCount), TimeSpan.FromMilliseconds(50), TimeSpan.Zero,
      cts.Token);
    scheduler.Interval(() =>
    {
      Interlocked.Increment(ref asyncCancelledCount);
      return Task.CompletedTask;
    }, TimeSpan.FromMilliseconds(50), TimeSpan.Zero, cts.Token);
    scheduler.Interval(() => Interlocked.Increment(ref otherCount), TimeSpan.FromMilliseconds(50), TimeSpan.Zero);

    await Task.Delay(200);
    await cts.CancelAsync();
    // an execution that already started may still finish
    await Task.Delay(150);
    var countAfterCancel = Volatile.Read(ref cancelledCount);
    var asyncCountAfterCancel = Volatile.Read(ref asyncCancelledCount);
    var otherAfterCancel = Volatile.Read(ref otherCount);

    await Task.Delay(300);
    Assert.True(countAfterCancel > 0);
    Assert.Equal(countAfterCancel, Volatile.Read(ref cancelledCount));
    Assert.Equal(asyncCountAfterCancel, Volatile.Read(ref asyncCancelledCount));
    Assert.True(Volatile.Read(ref otherCount) > otherAfterCancel);
  }

  [Fact]
  public async Task AlreadyCancelledTokenNeverRuns()
  {
    var wasCalled = false;
    using var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.OneOff(() => { wasCalled = true; }, TimeSpan.Zero, new CancellationToken(true));
    scheduler.Cron(() =>
    {
      wasCalled = true;
      return Task.CompletedTask;
    }, "* * * * * ?", TimeZoneInfo.Utc, TimeSpan.Zero, new CancellationToken(true));

    await Task.Delay(1200);
    Assert.False(wasCalled);
  }

  [Fact]
  public async Task CancellingTokenDuringExecutionIsNoError()
  {
    var started = new TaskCompletionSource();
    using var cts = new CancellationTokenSource();
    // the error handler runs on a scheduler thread, where Assert.Fail would go unnoticed
    Exception? cancelledError = null;
    Exception? error = null;
    using var scheduler = new MoBroScheduler(_logger.Object, e => cancelledError = e);
    using var failingScheduler = new MoBroScheduler(_logger.Object, e => error = e);

    scheduler.OneOff(async () =>
    {
      started.SetResult();
      await Task.Delay(Timeout.Infinite, cts.Token);
    }, TimeSpan.Zero, cts.Token);
    // without a cancelled token of its own, the same exception still is a failure
    failingScheduler.OneOff(() => throw new OperationCanceledException(), TimeSpan.Zero);

    await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    await cts.CancelAsync();
    await Task.Delay(200);
    Assert.Null(cancelledError);
    Assert.IsAssignableFrom<OperationCanceledException>(error);
  }

  [Fact]
  public async Task FinishedOneOffNoLongerReactsToItsToken()
  {
    using var cts = new CancellationTokenSource();
    using var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.OneOff(() => { }, TimeSpan.Zero, cts.Token);
    await Task.Delay(200);
    await cts.CancelAsync();

    Assert.DoesNotContain(_logger.Invocations,
      i => i.Arguments.Any(a => a?.ToString()?.Contains("Removing cancelled job") == true));
  }

  private static void InterlockedMax(ref int target, int value)
  {
    int current;
    while ((current = Volatile.Read(ref target)) < value &&
           Interlocked.CompareExchange(ref target, value, current) != current)
    {
    }
  }

  [Fact]
  public async Task Cron_CallsAction()
  {
    var called = new TaskCompletionSource();
    using var scheduler = new MoBroScheduler(_logger.Object, e => called.TrySetException(e));

    scheduler.Cron(() => called.TrySetResult(), "* * * * * ?", TimeZoneInfo.Local, TimeSpan.Zero);

    await called.Task.WaitAsync(TimeSpan.FromSeconds(3));
  }

  [Fact]
  public void InvalidIntervalAndCronThrow()
  {
    using var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    Assert.ThrowsAny<ArgumentException>(() => scheduler.Interval(() => { }, TimeSpan.Zero, TimeSpan.Zero));
    Assert.ThrowsAny<ArgumentException>(() =>
      scheduler.Interval(() => Task.CompletedTask, TimeSpan.FromSeconds(-1), TimeSpan.Zero));
    Assert.ThrowsAny<ArgumentException>(() => scheduler.Cron(() => { }, "not a cron", TimeZoneInfo.Utc, TimeSpan.Zero));
  }

  [Fact]
  public async Task PauseBeforeFirstJobIsKept()
  {
    var callCount = 0;
    using var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.Pause();
    scheduler.Interval(() => Interlocked.Increment(ref callCount), TimeSpan.FromMilliseconds(50), TimeSpan.Zero);

    await Task.Delay(300);
    Assert.Equal(0, Volatile.Read(ref callCount));

    scheduler.Resume();
    await Task.Delay(300);
    Assert.True(Volatile.Read(ref callCount) > 0);
  }

  [Fact]
  public void PauseResumeAndClearAfterDisposeDoNothing()
  {
    var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));
    scheduler.Dispose();

    scheduler.Pause();
    scheduler.Resume();
    scheduler.Clear();
  }

  [Fact]
  public async Task TestIntervalPauseAndResume()
  {
    var callCount = 0;
    var action = () => { callCount++; };
    var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.Interval(action, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(200));

    await Task.Delay(100);
    Assert.Equal(0, callCount);

    await Task.Delay(500);
    Assert.True(callCount > 1);

    scheduler.Pause();
    // an execution that already started may still finish
    await Task.Delay(150);
    var countAfterPause = callCount;

    await Task.Delay(500);
    Assert.Equal(countAfterPause, callCount);

    scheduler.Resume();

    await Task.Delay(200);
    Assert.True(callCount > countAfterPause);
  }
}