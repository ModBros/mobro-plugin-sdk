# mobro-plugin-sdk

The SDK for writing plugins for [MoBro](https://mobro.app), a Windows app for monitoring PCs. It is published as two
NuGet packages. The user documentation is at [developer.mobro.app](https://developer.mobro.app/plugins/intro/).

## Commands

```
dotnet build
dotnet test
dotnet test --filter FullyQualifiedName~BuilderTests
dotnet test --filter FullyQualifiedName~BuilderTests.MetricTest
```

Create the NuGet packages with `dotnet build -c Release`, which writes them to `bin/Release` of each project.
`dotnet pack` on `SDK` fails on a clean checkout.

## One contract, two implementations

`SDK.Core` defines the contract. MoBro and `SDK` each implement it:

```mermaid
flowchart LR
  plugin[Plugin] -->|references| sdk[SDK: runs a plugin locally]
  sdk -->|implements| core[SDK.Core: interfaces, models, builders]
  mobro[MoBro, separate repo: runs installed plugins] -->|implements| core
```

- **The local implementation in `SDK` behaves like MoBro.** A plugin that works locally has to work in MoBro, and the
  other way round. Before changing validation, registration, scheduling or storage, find out what MoBro does. If you
  cannot see its code, ask. Comments starting with "like MoBro" mark places that follow it on purpose.
- **`SDK.Core` has no package references.** MoBro ships this assembly to load plugins.
- **A new interface member without a default implementation is a breaking change** for everyone who implements the
  interface, and plugins that use it need a newer MoBro. Mark it as breaking in the changelog.
- **Namespaces do not show the project.** Both projects use the root namespace `MoBro.Plugin.SDK`, so check the file
  path to see where a type lives.
- `SDK.Core` is merged into the `MoBro.Plugin.SDK` package, so plugin authors reference only that one.

## Changes that reach several places

- **Injectable service:** plugins get their services through their only public constructor. Add the new type to the map
  in `MoBroPluginWrapper.CreateInstance` and to the docs of `IMoBroPlugin`. MoBro passes its own map to the shared
  `MoBroPluginActivator`, so it needs the same change.
- **Core type or category:** the enum name in lower case is the id, so renaming a value breaks plugins. A new
  `CoreMetricType` also needs its value type in `CoreMetricTypeExtensions`, and MoBro has to know every new value.
- **Settings field or plugin config:** update the JSON schemas in `SDK.Json/mobro-plugin-config`. They describe the
  `mobro_plugin_config.json` file of a plugin and must match what MoBro and the plugin CLI (`PluginMetaDataReader`)
  accept. `JsonSchemaTests` only checks that every settings field type has a schema, and the values of `platforms`.

## Items and values

- Items are created with the staged builders behind `MoBroItem`. Each builder implements a chain of `I*Stage`
  interfaces, so the compiler enforces the order of the calls. Return the interface, never the builder class.
- Validation lives in `SDK/Extensions`. The validation attributes belong on the model classes, not on the interfaces.
- `MoBroService.Register` shortens long labels and descriptions first, then validates. It logs and skips an invalid
  item, and a category or group together with its whole tree.
- `UpdateMetricValue` ignores values of unregistered metrics. An invalid value of a registered metric throws a
  `MetricValueValidationException`.

## Conventions

- Indent C# with 2 spaces and `.csproj` files with 4.
- Document every public member with XML docs, including `<exception>`. Plugin authors see them in their IDE.
- Check arguments with `ArgumentNullException.ThrowIfNull` in `SDK.Core` and with `Guard.Against` in `SDK`.
- Commit messages: `feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`, `release:`, followed by a short summary.
- Add every user-facing change to the top `## x.y.z - Unreleased` section of `CHANGELOG.md`. Create the section if the
  top entry is already released.
- `README.md` is also shown on nuget.org. Use absolute links and plain Markdown there.

## Ask the maintainer first

- Changing `LICENSE` or `PackageLicenseExpression`.
- Releasing: version bumps, tags and running `publish_nuget.bat`. A release is a `release: vX.Y.Z` commit that sets the
  changelog date and the same `VersionPrefix` in `SDK.csproj` and `SDK.Core.csproj`, tagged `X.Y.Z` without the `v`.
