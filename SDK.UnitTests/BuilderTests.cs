using System.Globalization;
using MoBro.Plugin.SDK.Builders;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Models.Settings;

namespace MoBro.SDK.UnitTests;

public class BuilderTests
{
  [Fact]
  public void CategoryTest()
  {
    var category = MoBroItem.CreateCategory()
      .WithId("id1")
      .WithLabel("category1", "desc1")
      .WithSubCategory(sub => sub
        .WithId("sub1")
        .WithLabel("subcategory1")
        .WithIcon("test.png")
        .Build()
      )
      .Build();

    Assert.Equal("id1", category.Id);
    Assert.Equal("category1", category.Label);
    Assert.Equal("desc1", category.Description);
    Assert.Null(category.Icon);
    Assert.NotNull(category.SubCategories);
    Assert.Collection(category.SubCategories, sub =>
    {
      Assert.Equal("sub1", sub.Id);
      Assert.Equal("subcategory1", sub.Label);
      Assert.Null(sub.Description);
      Assert.Equal("test.png", sub.Icon);
      Assert.NotNull(sub.SubCategories);
      Assert.Empty(sub.SubCategories);
    });
  }

  [Fact]
  public void GroupTest()
  {
    var group = MoBroItem.CreateGroup()
      .WithId("group1")
      .WithLabel("label", "description")
      .WithSubGroup(sub => sub
        .WithId("sub1")
        .WithLabel("subgroup1")
        .WithIcon("test.png")
        .Build())
      .Build();

    Assert.Equal("group1", group.Id);
    Assert.Equal("label", group.Label);
    Assert.Equal("description", group.Description);
    Assert.Null(group.Icon);
    Assert.NotNull(group.SubGroups);
    Assert.Collection(group.SubGroups, sub =>
    {
      Assert.Equal("sub1", sub.Id);
      Assert.Equal("subgroup1", sub.Label);
      Assert.Null(sub.Description);
      Assert.Equal("test.png", sub.Icon);
      Assert.NotNull(sub.SubGroups);
      Assert.Empty(sub.SubGroups);
    });
  }

  [Fact]
  public void ResourceTest()
  {
    var image = MoBroItem.CreateResource()
      .WithId("r1")
      .WithAlt("alt1")
      .Image()
      .FromRelativePath("Usings.cs")
      .Build();

    Assert.Equal("r1", image.Id);
    Assert.Equal("alt1", image.Alt);
    Assert.Equal("Usings.cs", image.RelativeFilePath);

    var icon = MoBroItem.CreateResource()
      .WithId("r2")
      .WithoutAlt()
      .Icon()
      .AddFromAbsolutePath(Path.Combine(Directory.GetCurrentDirectory(), "Usings.cs"))
      .Build();

    Assert.Equal("r2", icon.Id);
    Assert.Null(icon.Alt);
    Assert.NotEmpty(icon.RelativeFilePaths);
    Assert.Equal("Usings.cs", icon.RelativeFilePaths[IconSize.Default]);
  }

  [Fact]
  public void MetricTypeTest()
  {
    var customType = MoBroItem.CreateMetricType()
      .WithId("type1")
      .WithLabel("label")
      .OfValueType(MetricValueType.Custom)
      .Build();

    Assert.Equal("type1", customType.Id);
    Assert.Equal("label", customType.Label);
    Assert.Null(customType.Description);
    Assert.Equal(MetricValueType.Custom, customType.ValueType);
    Assert.Null(customType.BaseUnit);
    Assert.NotNull(customType.Units);
    Assert.Empty(customType.Units);

    var numericType = MoBroItem.CreateMetricType()
      .WithId("type2")
      .WithLabel("label", "desc")
      .OfValueType(MetricValueType.Numeric)
      .WithIcon("icon.png")
      .WithBaseUnit(bu => bu
        .WithLabel("BaseUnit")
        .WithAbbreviation("BU")
        .Build())
      .WithDerivedUnit(u => u
        .WithConversionFormula("x = x/2", "x = x*2")
        .WithLabel("Unit1")
        .WithAbbreviation("U1")
        .Build())
      .WithDerivedUnit(u => u
        .WithConversionFormula("x = x/3", "x = x*3")
        .WithLabel("Unit2", "desc2")
        .WithAbbreviation("U2")
        .Build())
      .Build();

    Assert.Equal("type2", numericType.Id);
    Assert.Equal("label", numericType.Label);
    Assert.Equal("desc", numericType.Description);
    Assert.Equal(MetricValueType.Numeric, numericType.ValueType);
    Assert.Equal("BaseUnit", numericType.BaseUnit?.Label);
    Assert.Equal("BU", numericType.BaseUnit?.Abbreviation);
    Assert.Null(numericType.BaseUnit?.Description);
    Assert.Equal("x", numericType.BaseUnit?.FromBaseFormula);

    Assert.NotNull(numericType.Units);
    Assert.NotEmpty(numericType.Units);
    Assert.Collection(numericType.Units, u1 =>
    {
      Assert.Equal("Unit1", u1.Label);
      Assert.Equal("U1", u1.Abbreviation);
      Assert.Null(u1.Description);
      Assert.Equal("x = x/2", u1.FromBaseFormula);
      Assert.Equal("x = x*2", u1.ToBaseFormula);
    }, u2 =>
    {
      Assert.Equal("Unit2", u2.Label);
      Assert.Equal("U2", u2.Abbreviation);
      Assert.Equal("desc2", u2.Description);
      Assert.Equal("x = x/3", u2.FromBaseFormula);
      Assert.Equal("x = x*3", u2.ToBaseFormula);
    });
  }

  [Fact]
  public void MetricTest()
  {
    var metric = MoBroItem.CreateMetric()
      .WithId("id1")
      .WithLabel("label")
      .OfType("type1")
      .OfCategory("category1")
      .OfNoGroup()
      .AsStaticValue()
      .Build();

    Assert.Equal("id1", metric.Id);
    Assert.Equal("label", metric.Label);
    Assert.Null(metric.Description);
    Assert.Equal("type1", metric.TypeId);
    Assert.Equal("category1", metric.CategoryId);
    Assert.Null(metric.GroupId);
    Assert.True(metric.IsStatic);
  }

  [Fact]
  public void CoreIdsIgnoreCurrentCultureTest()
  {
    var culture = CultureInfo.CurrentCulture;
    try
    {
      // Turkish lower cases 'I' to a dotless 'ı'
      CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

      var metric = MoBroItem.CreateMetric()
        .WithId("id1")
        .WithLabel("label")
        .OfType(CoreMetricType.Icon)
        .OfCategory(CoreCategory.Miscellaneous)
        .OfNoGroup()
        .Build();

      Assert.Equal("icon", metric.TypeId);
    }
    finally
    {
      CultureInfo.CurrentCulture = culture;
    }
  }

  [Fact]
  public void ActionTest()
  {
    var action = MoBroItem.CreateAction()
      .WithId("id1")
      .WithLabel("label")
      .OfCategory("category1")
      .OfGroup("group1")
      .WithMetric("metric1")
      .WithHandler(_ => { })
      .Build();

    Assert.Equal("id1", action.Id);
    Assert.Equal("label", action.Label);
    Assert.Null(action.Description);
    Assert.Equal("category1", action.CategoryId);
    Assert.Equal("group1", action.GroupId);
    Assert.Equal("metric1", action.MetricId);
  }

  [Fact]
  public void ReusedBuilderDoesNotShareCollections()
  {
    var actionBuilder = MoBroItem.CreateAction()
      .WithId("action1")
      .WithLabel("label")
      .OfCategory("category1")
      .OfNoGroup()
      .WithNoMetric()
      .WithHandler(_ => { })
      .WithSetting(s => s
        .WithName("setting1")
        .WithLabel("label")
        .OfTypeCheckbox()
        .Build());

    var action1 = actionBuilder.Build();
    var action2 = actionBuilder.Build();

    Assert.NotSame(action1.Settings, action2.Settings);
    Assert.Single(action1.Settings);
    Assert.Single(action2.Settings);

    var typeBuilder = MoBroItem.CreateMetricType()
      .WithId("type1")
      .WithLabel("label")
      .OfValueType(MetricValueType.Numeric)
      .WithBaseUnit(bu => bu
        .WithLabel("BaseUnit")
        .WithAbbreviation("BU")
        .Build())
      .WithDerivedUnit(u => u
        .WithConversionFormula("x = x/2", "x = x*2")
        .WithLabel("Unit1")
        .WithAbbreviation("U1")
        .Build());

    var type1 = typeBuilder.Build();
    var type2 = typeBuilder.Build();

    Assert.NotSame(type1.Units, type2.Units);
    Assert.Single(type1.Units!);
    Assert.Single(type2.Units!);

    var categoryBuilder = MoBroItem.CreateCategory()
      .WithId("category1")
      .WithLabel("label")
      .WithSubCategory(sub => sub
        .WithId("sub1")
        .WithLabel("subcategory1")
        .Build());

    var category1 = categoryBuilder.Build();
    var category2 = categoryBuilder.Build();

    Assert.NotSame(category1.SubCategories, category2.SubCategories);
    Assert.Single(category1.SubCategories!);
    Assert.Single(category2.SubCategories!);

    var groupBuilder = MoBroItem.CreateGroup()
      .WithId("group1")
      .WithLabel("label")
      .WithSubGroup(sub => sub
        .WithId("sub1")
        .WithLabel("subgroup1")
        .Build());

    var group1 = groupBuilder.Build();
    var group2 = groupBuilder.Build();

    Assert.NotSame(group1.SubGroups, group2.SubGroups);
    Assert.Single(group1.SubGroups!);
    Assert.Single(group2.SubGroups!);
  }

  [Fact]
  public void ReusedSettingsBuilderDoesNotShareSelectOptions()
  {
    var builder = MoBroItem.CreateAction()
      .WithId("action1")
      .WithLabel("label")
      .OfCategory("category1")
      .OfNoGroup()
      .WithNoMetric()
      .WithHandler(_ => { });

    SettingsFieldSelect? select1 = null;
    SettingsFieldSelect? select2 = null;
    builder.WithSetting(s =>
    {
      var stage = s
        .WithName("setting1")
        .WithLabel("label")
        .OfTypeSelect()
        .WithOption("label1", "value1");
      select1 = stage.Build();
      select2 = stage.Build();
      return select1;
    });

    Assert.NotNull(select1);
    Assert.NotNull(select2);
    Assert.NotSame(select1.Options, select2.Options);

    select1.AddOption("label2", "value2");
    Assert.Equal(2, select1.Options.Count);
    Assert.Single(select2.Options);
  }

  [Fact]
  public void SecretSettingTest()
  {
    var action = MoBroItem.CreateAction()
      .WithId("action1")
      .WithLabel("label")
      .OfCategory("category1")
      .OfNoGroup()
      .WithNoMetric()
      .WithHandler(_ => { })
      .WithSetting(s => s
        .WithName("token")
        .WithLabel("Token", "desc")
        .AsRequired()
        .OfTypeSecret()
        .WithRegex("^[a-z]+$")
        .Build())
      .Build();

    var secret = Assert.IsType<SettingsFieldSecret>(Assert.Single(action.Settings));
    Assert.Equal("token", secret.Name);
    Assert.Equal("Token", secret.Label);
    Assert.Equal("desc", secret.Description);
    Assert.True(secret.Required);
    Assert.Equal("^[a-z]+$", secret.Regex);

    // MoBro reads the field from the plugin config by its 'secret' type discriminator
    var json = System.Text.Json.JsonSerializer.Serialize<SettingsFieldBase>(secret);
    Assert.Contains("\"type\":\"secret\"", json);
    var read = Assert.IsType<SettingsFieldSecret>(System.Text.Json.JsonSerializer.Deserialize<SettingsFieldBase>(json));
    Assert.Equal("token", read.Name);
    Assert.Equal("^[a-z]+$", read.Regex);
  }

  [Fact]
  public void MetricOfNullGroupThrows()
  {
    var stage = MoBroItem
      .CreateMetric()
      .WithId("metric")
      .WithLabel("label")
      .OfType(CoreMetricType.Numeric)
      .OfNoCategory();

    Assert.Throws<ArgumentNullException>(() => stage.OfGroup((MoBro.Plugin.SDK.Models.Categories.Group)null!));
  }
}
