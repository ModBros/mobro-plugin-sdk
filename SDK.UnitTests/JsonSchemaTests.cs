using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoBro.Plugin.SDK.Models.Settings;

namespace MoBro.SDK.UnitTests;

public class JsonSchemaTests
{
  [Fact]
  public void EverySettingsFieldTypeHasASchemaTest()
  {
    var schemaDir = FindSchemaDirectory();
    var discriminators = typeof(SettingsFieldBase)
      .GetCustomAttributes<JsonDerivedTypeAttribute>()
      .Select(a => (string)a.TypeDiscriminator!)
      .Order()
      .ToList();

    using var settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(schemaDir, "mobro-plugin-settings.schema.json")));
    var refs = settings.RootElement.GetProperty("items").GetProperty("oneOf").EnumerateArray()
      .Select(e => e.GetProperty("$ref").GetString()!)
      .ToList();

    Assert.Equal(discriminators, refs.Select(r => r.Replace("mobro-plugin-settings-field-", "").Replace(".schema.json", ""))
      .Order());
    foreach (var discriminator in discriminators)
    {
      using var field = JsonDocument.Parse(
        File.ReadAllText(Path.Combine(schemaDir, $"mobro-plugin-settings-field-{discriminator}.schema.json")));
      var types = field.RootElement.GetProperty("properties").GetProperty("type").GetProperty("enum").EnumerateArray()
        .Select(e => e.GetString());
      Assert.Equal([discriminator], types);
    }
  }

  private static string FindSchemaDirectory()
  {
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
    {
      var schemaDir = Path.Combine(dir.FullName, "SDK.Json", "mobro-plugin-config");
      if (Directory.Exists(schemaDir)) return schemaDir;
    }

    throw new DirectoryNotFoundException("SDK.Json/mobro-plugin-config not found above " + AppContext.BaseDirectory);
  }
}
