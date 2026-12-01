using Microsoft.Extensions.Logging;
using MoBro.Plugin.SDK.Builders;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Models;
using MoBro.Plugin.SDK.Models.Categories;
using MoBro.Plugin.SDK.Models.Metrics;
using MoBro.Plugin.SDK.Services;
using Moq;

namespace MoBro.SDK.UnitTests;

public class MoBroServiceTests
{
  private readonly MoBroService _service;

  public MoBroServiceTests()
  {
    _service = new MoBroService(new Mock<ILogger>().Object);
  }

  [Fact]
  public void RegisterAndGetTest()
  {
    var category = CreateCategory("cat1");

    _service.Register(category);

    Assert.Single(_service.GetAll());
    Assert.True(_service.TryGet<Category>("cat1", out var registered));
    Assert.Equal(category, registered);
    Assert.Single(_service.GetAll<Category>());
    Assert.Empty(_service.GetAll<Metric>());
  }

  [Fact]
  public void UpdateDefaultMetricValueThrowsValidationExceptionTest()
  {
    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue(default(MetricValue)));
    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValues([default]));
  }

  [Fact]
  public void RegisterEnumerableTest()
  {
    _service.Register([CreateCategory("cat1"), CreateMetric("m1", "cat1")]);

    Assert.Equal(2, _service.GetAll().Count());
  }

  [Fact]
  public void TryGetReturnsFalseForUnknownOrWrongTypeTest()
  {
    _service.Register(CreateCategory("cat1"));

    Assert.False(_service.TryGet<Category>("unknown", out var unknown));
    Assert.Null(unknown);
    Assert.False(_service.TryGet<Metric>("cat1", out var wrongType));
    Assert.Null(wrongType);
  }

  [Fact]
  public void RegisterNullThrowsArgumentNullExceptionTest()
  {
    Assert.Throws<ArgumentNullException>(() => _service.Register((IMoBroItem)null!));
    Assert.Throws<ArgumentNullException>(() => _service.Register((IEnumerable<IMoBroItem>)null!));
  }

  [Fact]
  public void RegisterTruncatesLabelAndDescriptionTest()
  {
    var longLabel = new string('a', 100);
    var longDescription = new string('b', 300);

    _service.Register(MoBroItem.CreateCategory()
      .WithId("cat1")
      .WithLabel(longLabel, longDescription)
      .Build());

    Assert.True(_service.TryGet<Category>("cat1", out var category));
    Assert.Equal(64, category.Label.Length);
    Assert.EndsWith("...", category.Label);
    Assert.NotNull(category.Description);
    Assert.Equal(256, category.Description.Length);
    Assert.EndsWith("...", category.Description);
  }

  [Fact]
  public void UnregisterRemovesItemAndValueTest()
  {
    RegisterMetric("m1");
    _service.UpdateMetricValue("m1", 5);

    _service.Unregister("m1");

    Assert.Empty(_service.GetAll<Metric>());
    Assert.Empty(_service.GetMetricValues());
    Assert.Null(_service.GetMetricValue("m1"));
  }

  [Fact]
  public void ClearRegistrationClearsItemsAndValuesTest()
  {
    RegisterMetric("m1");
    _service.UpdateMetricValue("m1", 5);

    Assert.Single(_service.GetAll<Metric>());
    Assert.Single(_service.GetMetricValues());

    _service.ClearRegistration();

    Assert.Empty(_service.GetAll());
    Assert.Empty(_service.GetMetricValues());
    Assert.Null(_service.GetMetricValue("m1"));
  }

  [Fact]
  public void LocalTimestampIsConvertedToUtcTest()
  {
    var local = new DateTime(2024, 7, 1, 12, 0, 0, DateTimeKind.Local);
    var unspecified = new DateTime(2024, 7, 1, 12, 0, 0, DateTimeKind.Unspecified);

    var converted = new MetricValue("m1", local, 1).Timestamp;
    Assert.Equal(local.ToUniversalTime(), converted);
    Assert.Equal(DateTimeKind.Utc, converted.Kind);
    Assert.Equal(unspecified, new MetricValue("m1", unspecified, 1).Timestamp);
  }

  [Fact]
  public void LocalTimestampSetThroughThePropertyIsConvertedToUtcTest()
  {
    var local = new DateTime(2024, 7, 1, 12, 0, 0, DateTimeKind.Local);

    var initialized = new MetricValue { Id = "m1", Timestamp = local, Value = 1 }.Timestamp;
    var copied = (new MetricValue("m1", 1) with { Timestamp = local }).Timestamp;

    Assert.Equal(local.ToUniversalTime(), initialized);
    Assert.Equal(DateTimeKind.Utc, initialized.Kind);
    Assert.Equal(local.ToUniversalTime(), copied);
  }

  [Fact]
  public void RegisterSkipsAnInvalidItemAndRegistersTheOthersTest()
  {
    _service.Register([CreateCategory("valid1"), CreateCategory("invalid id"), CreateCategory("valid2")]);

    Assert.Equal(["valid1", "valid2"], _service.GetAll().Select(i => i.Id).Order());
  }

  [Fact]
  public void UpdateMetricValueTest()
  {
    RegisterMetric("m1");
    var timestamp = new DateTime(2024, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    _service.UpdateMetricValue("m1", 5);
    Assert.Equal(5, _service.GetMetricValue("m1")?.Value);

    _service.UpdateMetricValue("m1", 7, timestamp);
    var value = _service.GetMetricValue("m1");
    Assert.NotNull(value);
    Assert.Equal(7, value.Value.Value);
    Assert.Equal(new DateTimeOffset(timestamp), value.Value.Timestamp);

    _service.UpdateMetricValues([new MetricValue("m1", 9)]);
    Assert.Equal(9, _service.GetMetricValue("m1")?.Value);
    Assert.Single(_service.GetMetricValues());
  }

  [Fact]
  public void UpdateMetricValueOfUnregisteredMetricIsIgnoredTest()
  {
    _service.Register(CreateCategory("cat1"));

    // like MoBro: no error, e.g. for a value still pushed after the metric was unregistered
    _service.UpdateMetricValue("unknown", 5);
    _service.UpdateMetricValue("cat1", 5);
    _service.UpdateMetricValues([new MetricValue("unknown", "not even a valid value")]);

    Assert.Empty(_service.GetMetricValues());
  }

  [Fact]
  public void UpdateMetricValueWithInvalidTypeThrowsTest()
  {
    RegisterMetric("m1");

    Assert.Throws<MetricValueValidationException>(() => _service.UpdateMetricValue("m1", "not a number"));
  }

  [Fact]
  public void UpdateMetricValueAcceptsNullTest()
  {
    RegisterMetric("m1");

    _service.UpdateMetricValue("m1", null);

    Assert.Null(_service.GetMetricValue("m1")?.Value);
  }

  [Fact]
  public void ErrorThrowsPluginExceptionTest()
  {
    var messageException = Assert.Throws<PluginException>(() => _service.Error("something went wrong"));
    Assert.Contains("something went wrong", messageException.Message);

    var inner = new InvalidOperationException("inner");
    var wrappedException = Assert.Throws<PluginException>(() => _service.Error(inner));
    Assert.Equal(inner, wrappedException.InnerException);
  }

  [Fact]
  public void RegisterCategoryRegistersItsSubCategoriesAsItemsTest()
  {
    _service.Register(Tree("root", Tree("child", Tree("grandchild"))));

    Assert.Equal(3, _service.GetAll<Category>().Count());
    Assert.True(_service.TryGet<Category>("grandchild", out _));

    // a metric can be assigned to a sub-category
    _service.Register(CreateMetric("m1", "grandchild"));
    Assert.True(_service.TryGet<Metric>("m1", out _));
  }

  [Fact]
  public void RegisterGroupRegistersItsSubGroupsAsItemsTest()
  {
    _service.Register(new Group
    {
      Id = "g1", Label = "label", SubGroups = [new Group { Id = "g1.sub", Label = "label" }]
    });
    _service.Register(CreateCategory("cat1"));

    _service.Register(MoBroItem.CreateMetric()
      .WithId("m1")
      .WithLabel("label")
      .OfType(CoreMetricType.Numeric)
      .OfCategory("cat1")
      .OfGroup("g1.sub")
      .AsDynamicValue()
      .Build());

    Assert.True(_service.TryGet<Group>("g1.sub", out _));
    Assert.True(_service.TryGet<Metric>("m1", out _));
  }

  [Fact]
  public void RegisterSkipsSubCategoriesNestedDeeperThanThreeLevelsTest()
  {
    _service.Register(Tree("l1", Tree("l2", Tree("l3", Tree("l4")))));

    Assert.Empty(_service.GetAll());
  }

  [Fact]
  public void RegisterSkipsTheWholeTreeOfAnInvalidSubCategoryTest()
  {
    var root = Tree("root", Tree("valid"), new Category { Id = "invalid id", Label = "label" });

    _service.Register(root);

    Assert.Empty(_service.GetAll());
  }

  [Fact]
  public void RegisterSkipsATreeUsingAnIdTwiceTest()
  {
    _service.Register(Tree("root", Tree("dup"), Tree("dup")));

    // a cyclic object graph ends the same way
    var cyclic = Tree("cyclic");
    cyclic.SubCategories = [cyclic];
    _service.Register(cyclic);

    Assert.Empty(_service.GetAll());
  }

  [Fact]
  public void UnregisterRemovesAllSubCategoriesButKeepsTheParentOfARemovedChildTest()
  {
    _service.Register(Tree("root", Tree("child", Tree("grandchild")), Tree("sibling")));

    _service.Unregister("child");
    Assert.Equal(["root", "sibling"], _service.GetAll<Category>().Select(c => c.Id).Order());

    _service.Unregister("root");
    Assert.Empty(_service.GetAll());
  }

  [Fact]
  public void RegisterAsARootAfterBeingASubCategoryDropsTheParentTest()
  {
    _service.Register(Tree("root", Tree("child")));
    _service.Register(Tree("child"));

    _service.Unregister("root");

    Assert.True(_service.TryGet<Category>("child", out _));
  }

  private static Category Tree(string id, params Category[] children) =>
    new() { Id = id, Label = "label", SubCategories = children.ToList() };

  private void RegisterMetric(string id)
  {
    _service.Register(CreateCategory("cat1"));
    _service.Register(CreateMetric(id, "cat1"));
  }

  private static Category CreateCategory(string id) => MoBroItem.CreateCategory()
    .WithId(id)
    .WithLabel("label")
    .Build();

  private static Metric CreateMetric(string id, string categoryId) => MoBroItem.CreateMetric()
    .WithId(id)
    .WithLabel("label")
    .OfType(CoreMetricType.Numeric)
    .OfCategory(categoryId)
    .OfNoGroup()
    .AsDynamicValue()
    .Build();
}
