# mobro-plugin-sdk

[![Nuget](https://img.shields.io/nuget/v/MoBro.Plugin.SDK?style=flat-square)](https://www.nuget.org/packages/MoBro.Plugin.SDK)
![GitHub](https://img.shields.io/github/license/ModBros/mobro-plugin-sdk)
[![MoBro](https://img.shields.io/badge/-MoBro-red.svg)](https://mobro.app)
[![Discord](https://img.shields.io/discord/620204412706750466.svg?color=7389D8&labelColor=6A7EC2&logo=discord&logoColor=ffffff&style=flat-square)](https://discord.com/invite/DSNX4ds)

The official SDK to develop plugins for [MoBro](https://mobro.app) in C#. Plugins read data from hardware sensors,
programs or web APIs and provide it to MoBro as metrics. They can also provide actions that users trigger from their
dashboards.

This page is a short overview. For the details, see the developer documentation:

- [Introduction](https://developer.mobro.app/plugins/intro/)
- [Create your first plugin](https://developer.mobro.app/plugins/getting-started/setup/)
- [Test a plugin](https://developer.mobro.app/plugins/in-depth/local-testing/)
- [Upgrade to a new SDK version](https://developer.mobro.app/plugins/further-resources/upgrading/)

## Installation

Requires the [.NET SDK](https://dotnet.microsoft.com/download) 10.0 or later, and Windows 10 or 11 (x64).

```
dotnet add package MoBro.Plugin.SDK
```

Instead of starting from scratch, you can use the [plugin template](https://github.com/ModBros/mobro-plugin-template)
or look at the [example plugins](https://developer.mobro.app/plugins/further-resources/examples/).

## Quick start

A plugin implements `IMoBroPlugin`. The services it needs are passed to its constructor:

```csharp
using MoBro.Plugin.SDK;
using MoBro.Plugin.SDK.Builders;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Services;

public sealed class Plugin(IMoBroService service, IMoBroScheduler scheduler) : IMoBroPlugin
{
  public void Init()
  {
    service.Register(MoBroItem
      .CreateMetric()
      .WithId("random")
      .WithLabel("Random number")
      .OfType(CoreMetricType.Numeric)
      .OfNoCategory()
      .OfNoGroup()
      .Build());

    scheduler.Interval(
      () => service.UpdateMetricValue("random", Random.Shared.Next(100)),
      TimeSpan.FromSeconds(1),
      TimeSpan.Zero);
  }
}
```

### Run it locally

You can run and debug a plugin without MoBro, for example from a console project:

```csharp
using MoBro.Plugin.SDK;

using var plugin = MoBroPluginBuilder
  .Create<Plugin>()
  .WithSetting("some_setting", "value")
  .Build();

Console.ReadLine();
```

The SDK then logs the registered items and metric values to the console.

### Run it in MoBro

Add a [`mobro_plugin_config.json`](https://developer.mobro.app/plugins/in-depth/json-config/) file to the project and
[prepare the project file](https://developer.mobro.app/plugins/getting-started/setup/). Then install the plugin with the
[MoBro Plugin CLI](https://github.com/ModBros/mobro-plugin-cli):

```
mobro install .
```

If the plugin also runs on Linux, add `"platforms": ["windows", "linux"]` to the configuration file. The CLI then builds
one package for both. Without it, the plugin counts as made for Windows.

The CLI also packs plugins and
[publishes them to the marketplace](https://developer.mobro.app/plugins/in-depth/marketplace/).

## Packages

| Package                 | Content                                                                                       |
|-------------------------|-----------------------------------------------------------------------------------------------|
| `MoBro.Plugin.SDK`      | The package to reference in a plugin. Contains the core and the tools to run a plugin locally |
| `MoBro.Plugin.SDK.Core` | Only the interfaces and types that MoBro needs to load a plugin. Has no dependencies          |

## Support

Questions or problems? Visit us on [Discord](https://discord.com/invite/DSNX4ds). For changes between versions, see the
[changelog](https://github.com/ModBros/mobro-plugin-sdk/blob/main/CHANGELOG.md).

## License

[MIT](https://github.com/ModBros/mobro-plugin-sdk/blob/main/LICENSE)
