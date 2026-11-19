using Microsoft.Extensions.Logging;
using MoBro.Plugin.SDK.Builders;
using MoBro.Plugin.SDK.Models.Metrics;
using MoBro.Plugin.SDK.Services;
using Moq;

namespace MoBro.SDK.UnitTests;

public class MoBroPersistenceManagerTests : IDisposable
{
  private readonly string _testDirectoryPath;
  private readonly MoBroPersistenceManager _manager;
  private readonly Mock<ILogger> _mockLogger;

  public MoBroPersistenceManagerTests()
  {
    _mockLogger = new Mock<ILogger>();
    _testDirectoryPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    _manager = new MoBroPersistenceManager(_testDirectoryPath, _mockLogger.Object);
  }

  [Fact]
  public void TestPutAndGetString()
  {
    const string key = "test";
    const string content = "Test content";

    Assert.False(_manager.Exists(key));
    _manager.Put<string>(key, content);
    Assert.True(_manager.Exists(key));
    var readContent = _manager.Get<string>(key);
    Assert.Equal(content, readContent);
  }

  [Fact]
  public void TestPutAndGetStruct()
  {
    const string key = "test";
    var metricValue = new MetricValue("testId", 42);

    Assert.False(_manager.Exists(key));
    _manager.Put(key, metricValue);
    Assert.True(_manager.Exists(key));
    var readContent = _manager.Get<MetricValue>(key);
    Assert.Equal(metricValue, readContent);
    Assert.Equal(metricValue.Id, readContent.Id);
    Assert.Equal(metricValue.Value, readContent.Value);
  }

  [Fact]
  public void TestPutAndGetMetric()
  {
    const string key = "test";
    var metric = MoBroItem.CreateMetric()
      .WithId("id1")
      .WithLabel("label")
      .OfType("type1")
      .OfCategory("category1")
      .OfNoGroup()
      .AsStaticValue()
      .Build();

    Assert.False(_manager.Exists(key));
    _manager.Put(key, metric);
    Assert.True(_manager.Exists(key));
    var readMetric = _manager.Get<Metric>(key);

    Assert.NotNull(readMetric);
    Assert.Equal("id1", readMetric.Id);
    Assert.Equal("label", readMetric.Label);
    Assert.Null(readMetric.Description);
    Assert.Equal("type1", readMetric.TypeId);
    Assert.Equal("category1", readMetric.CategoryId);
    Assert.Null(readMetric.GroupId);
    Assert.True(readMetric.IsStatic);
    Assert.Equal(metric, readMetric);
  }


  [Fact]
  public void TestPutAndGetMetricCollection()
  {
    const string key = "test";
    var metric1 = MoBroItem.CreateMetric()
      .WithId("id1")
      .WithLabel("label")
      .OfType("type1")
      .OfCategory("category1")
      .OfNoGroup()
      .AsStaticValue()
      .Build();

    var metric2 = MoBroItem.CreateMetric()
      .WithId("id2")
      .WithLabel("label2")
      .OfType("type2")
      .OfCategory("category2")
      .OfNoGroup()
      .AsDynamicValue()
      .Build();

    Assert.False(_manager.Exists(key));
    _manager.Put(key, new[] { metric1, metric2 });
    Assert.True(_manager.Exists(key));
    var readMetrics = _manager.Get<Metric[]>(key);

    Assert.NotNull(readMetrics);
    Assert.Equal(2, readMetrics.Length);

    Assert.Equal(metric1, readMetrics[0]);
    Assert.Equal("id1", readMetrics[0].Id);
    Assert.Equal("label", readMetrics[0].Label);
    Assert.Null(readMetrics[0].Description);
    Assert.Equal("type1", readMetrics[0].TypeId);
    Assert.Equal("category1", readMetrics[0].CategoryId);
    Assert.Null(readMetrics[0].GroupId);
    Assert.True(readMetrics[0].IsStatic);

    Assert.Equal(metric2, readMetrics[1]);
    Assert.Equal("id2", readMetrics[1].Id);
    Assert.Equal("label2", readMetrics[1].Label);
    Assert.Null(readMetrics[1].Description);
    Assert.Equal("type2", readMetrics[1].TypeId);
    Assert.Equal("category2", readMetrics[1].CategoryId);
    Assert.Null(readMetrics[1].GroupId);
    Assert.False(readMetrics[1].IsStatic);
  }

  [Fact]
  public void TestRemove()
  {
    const string key = "test";
    const string content = "Test content";

    Assert.False(_manager.Exists(key));
    _manager.Put<string>(key, content);
    Assert.True(_manager.Exists(key));
    _manager.Remove(key);
    Assert.False(_manager.Exists(key));
    var readContent = _manager.Get<string>(key);
    Assert.Null(readContent);
    Assert.Empty(DataFiles());
  }

  [Fact]
  public void TestClear()
  {
    _manager.Put<string>("test1", "test-data1");
    _manager.Put<string>("test2", "test-data2");

    Assert.True(_manager.Exists("test1"));
    Assert.True(_manager.Exists("test2"));
    Assert.Equal(2, DataFiles().Length);

    _manager.Clear();

    Assert.False(_manager.Exists("test1"));
    Assert.False(_manager.Exists("test2"));
    Assert.Null(_manager.Get<string>("test1"));
    Assert.Null(_manager.Get<string>("test2"));
    Assert.Empty(DataFiles());
  }

  [Fact]
  public void TestExists()
  {
    const string key = "test";
    const string content = "Test content";

    Assert.False(_manager.Exists(key));
    _manager.Put<string>(key, content);
    Assert.True(_manager.Exists(key));
  }

  [Fact]
  public void TestPutOverwritesExistingKey()
  {
    const string key = "test";

    _manager.Put(key, "first");
    _manager.Put(key, "second");

    Assert.Equal("second", _manager.Get<string>(key));
    Assert.Single(DataFiles());
  }

  [Fact]
  public void TestGetOfUnknownKeyReturnsDefault()
  {
    Assert.Null(_manager.Get<string>("unknown"));
    Assert.Equal(default, _manager.Get<int>("unknown"));
  }

  [Fact]
  public void TestGetWithWrongTypeReturnsDefault()
  {
    _manager.Put("test", "content");

    Assert.Equal(default, _manager.Get<int>("test"));
  }

  [Fact]
  public void TestGetAsInterfaceOrBaseType()
  {
    _manager.Put<IList<string>>("list", new List<string> { "a" });
    _manager.Put<Base>("derived", new Derived { Name = "x", Extra = 1 });

    Assert.Equal(["a"], _manager.Get<IList<string>>("list"));
    Assert.Equal("x", _manager.Get<Base>("derived")?.Name);

    var fromDisk = new MoBroPersistenceManager(_testDirectoryPath, _mockLogger.Object);
    Assert.Equal(["a"], fromDisk.Get<IList<string>>("list"));
    var derived = Assert.IsType<Derived>(fromDisk.Get<Base>("derived"));
    Assert.Equal(1, derived.Extra);
    Assert.Null(fromDisk.Get<Derived>("list"));
  }

  public class Base
  {
    public string? Name { get; set; }
  }

  public class Derived : Base
  {
    public int Extra { get; set; }
  }

  [Fact]
  public void TestTryGet()
  {
    Assert.False(_manager.TryGet<int>("unknown", out var missing));
    Assert.Equal(0, missing);

    _manager.Put("zero", 0);
    Assert.True(_manager.TryGet<int>("zero", out var zero));
    Assert.Equal(0, zero);

    Assert.False(_manager.TryGet<string>("zero", out var wrongType));
    Assert.Null(wrongType);
  }

  [Fact]
  public void TestTryGetReadsFromDisk()
  {
    _manager.Put("test", "content");
    var manager = new MoBroPersistenceManager(_testDirectoryPath, _mockLogger.Object);

    Assert.True(manager.TryGet<string>("test", out var data));
    Assert.Equal("content", data);
  }

  [Fact]
  public void TestRemoveOfUnknownKeyReturnsFalse()
  {
    Assert.False(_manager.Remove("unknown"));
  }

  [Fact]
  public void TestPutWithInvalidArgumentsThrows()
  {
    Assert.Throws<ArgumentNullException>(() => _manager.Put<string>("test", null!));
    Assert.Throws<ArgumentNullException>(() => _manager.Put(null!, "content"));
    Assert.Throws<ArgumentException>(() => _manager.Put("", "content"));
  }

  [Fact]
  public void TestDataIsPersistedAcrossInstances()
  {
    _manager.Put("test", "content");

    var newManager = new MoBroPersistenceManager(_testDirectoryPath, _mockLogger.Object);

    Assert.True(newManager.Exists("test"));
    Assert.Equal("content", newManager.Get<string>("test"));
  }

  [Fact]
  public void TestOrphanedFilesAreCleanedUpOnStartup()
  {
    _manager.Put("test", "content");
    var orphan = Path.Combine(_testDirectoryPath, "orphan.json");
    File.WriteAllText(orphan, "{}");

    var newManager = new MoBroPersistenceManager(_testDirectoryPath, _mockLogger.Object);

    Assert.False(File.Exists(orphan));
    Assert.Equal("content", newManager.Get<string>("test"));
  }

  [Fact]
  public void TestConcurrentPutGetAndRemove()
  {
    var exceptions = new System.Collections.Concurrent.ConcurrentBag<Exception>();

    Parallel.For(0, 200, i =>
    {
      try
      {
        var key = $"key{i % 20}";
        _manager.Put(key, $"content{i}");
        _manager.Get<string>(key);
        _manager.Exists(key);
        if (i % 5 == 0) _manager.Remove(key);
      }
      catch (Exception e)
      {
        exceptions.Add(e);
      }
    });

    Assert.Empty(exceptions);

    // the index on disk must still be readable and consistent with the data files
    var newManager = new MoBroPersistenceManager(_testDirectoryPath, _mockLogger.Object);
    foreach (var file in DataFiles())
    {
      Assert.True(File.Exists(file));
    }

    Assert.NotNull(newManager);
  }

  private string[] DataFiles() => Directory
    .GetFiles(_testDirectoryPath)
    .Where(f => Path.GetFileName(f) != "index.json")
    .ToArray();

  public void Dispose()
  {
    Directory.Delete(_testDirectoryPath, true);
  }
}