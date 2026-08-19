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
  public void OneOff_CallsActionAfterDelay()
  {
    var wasCalled = false;
    var action = () => { wasCalled = true; };
    var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.OneOff(action, TimeSpan.Zero);

    Task.Delay(100).Wait();
    Assert.True(wasCalled);
  }

  [Fact]
  public void Interval_CallsActionAtIntervals()
  {
    var callCount = 0;
    var action = () => { callCount++; };
    var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.Interval(action, TimeSpan.FromMilliseconds(100), TimeSpan.Zero);

    Task.Delay(500).Wait();
    Assert.True(callCount > 1);
  }


  [Fact]
  public void SchedulersAreIndependentOfEachOther()
  {
    var callCount = 0;
    using var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));
    using var otherScheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.Interval(() => Interlocked.Increment(ref callCount), TimeSpan.FromMilliseconds(50), TimeSpan.Zero);
    otherScheduler.Interval(() => { }, TimeSpan.FromMilliseconds(50), TimeSpan.Zero);

    Task.Delay(200).Wait();
    Assert.True(callCount > 0);

    // clearing one scheduler must not affect the jobs of the other one
    otherScheduler.Clear();
    var countAfterClear = Volatile.Read(ref callCount);

    Task.Delay(300).Wait();
    Assert.True(Volatile.Read(ref callCount) > countAfterClear);
  }

  [Fact]
  public void DisposeStopsScheduledJobs()
  {
    var callCount = 0;
    var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.Interval(() => Interlocked.Increment(ref callCount), TimeSpan.FromMilliseconds(50), TimeSpan.Zero);

    Task.Delay(200).Wait();
    Assert.True(callCount > 0);

    scheduler.Dispose();
    var countAfterDispose = Volatile.Read(ref callCount);

    Task.Delay(300).Wait();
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
  public void ErrorHandlerIsCalledOnFailingJob()
  {
    Exception? handled = null;
    using var scheduler = new MoBroScheduler(_logger.Object, e => handled = e);

    scheduler.OneOff(() => throw new InvalidOperationException("job failed"), TimeSpan.Zero);

    Task.Delay(300).Wait();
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
  public void TestIntervalPauseAndResume()
  {
    var callCount = 0;
    var action = () => { callCount++; };
    var scheduler = new MoBroScheduler(_logger.Object, e => Assert.Fail(e.Message));

    scheduler.Interval(action, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(200));

    Task.Delay(100).Wait();
    Assert.Equal(0, callCount);

    Task.Delay(500).Wait();
    Assert.True(callCount > 1);

    scheduler.Pause();
    var countAfterPause = callCount;

    Task.Delay(500).Wait();
    Assert.Equal(countAfterPause, callCount);

    scheduler.Resume();

    Task.Delay(200).Wait();
    Assert.True(callCount > countAfterPause);
  }
}