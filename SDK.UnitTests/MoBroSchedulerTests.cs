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
    var countAfterPause = callCount;

    await Task.Delay(500);
    Assert.Equal(countAfterPause, callCount);

    scheduler.Resume();

    await Task.Delay(200);
    Assert.True(callCount > countAfterPause);
  }
}