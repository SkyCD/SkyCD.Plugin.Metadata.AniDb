# AniDB Metadata for SkyCD

Looks anime entries up on AniDB and returns type, episodes, runtime, studio, staff and synopsis facts to description generators.

In SkyCD 3, open **Options → Plugins → Browse**, search for **AniDB Metadata**, install the plugin, and restart SkyCD.

Enable the OpenSubtitles plugin for automatic catalog enrichment.

## AniDB access

For title suggestions, SkyCD looks up exact titles and aliases in the [AniDB title dump](https://anidb.net/api/anime-titles.xml.gz). It keeps the title index in memory for 24 hours. An ambiguous match requires confirmation.

SkyCD uses its registered HTTP API client to retrieve metadata for a confirmed ID or anime URL. Use **Options → Plugins → AniDB → Test** to check the connection. To use a different [registered AniDB client](https://anidb.net/software/add), enter its name and numeric version in Options. Clear both fields to restore the default.

## Build and test

Install the .NET 10 SDK and configure the SkyCD GitHub Packages source with a credential that has `read:packages` access.
The integration tests use the SkyCD host main branch. Set `SkyCDHostRoot` to use an existing checkout.

```sh
git clone https://github.com/SkyCD/SkyCD.git .host/SkyCD
git -C .host/SkyCD checkout main
dotnet test tests/SkyCD.Plugin.Metadata.AniDb.Tests/SkyCD.Plugin.Metadata.AniDb.Tests.csproj -c Release
dotnet pack src/SkyCD.Plugin.Metadata.AniDb/SkyCD.Plugin.Metadata.AniDb.csproj -c Release
```

## Releases

A version tag prefixed with `v` runs the shared plugin release checks and publishes the package.
GitHub Pages publishes the [marketplace manifest](https://skycd.github.io/SkyCD.Plugin.Metadata.AniDb/plugins.json)
and [NuGet feed](https://skycd.github.io/SkyCD.Plugin.Metadata.AniDb/index.json).

## License

[MIT](LICENSE)
