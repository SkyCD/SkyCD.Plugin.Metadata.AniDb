[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.AniDb?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.AniDb?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.AniDb/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.AniDb/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.AniDb/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.AniDb/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.AniDb/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# AniDB Metadata

Fills in the missing details of your anime episode files from [AniDB](https://anidb.net), the free
community database of anime series. A file cataloged as `[SubGroup] Show Name - 07 [1080p].mkv` comes
back with the series title, the episode count, the running time, the studio, the director, the voice
cast, the year, the AniDB rating and the synopsis stored on the catalog entry, so searching and
sorting work on real values instead of a file name. Only the entry title, or an AniDB
number already stored on the entry, leaves your computer, and only as a lookup request to anidb.net.

## What it needs

- The catalog entry has to be a video file with a known file type, for example `video/x-matroska` or
  `video/mp4`. SkyCD records this while scanning a folder.
- The entry has to look like anime: an `IsAnime` flag, or `Anime` among its `Type` or `Genre` values.
  Anything else is skipped and nothing is downloaded.
- Filling descriptions from online facts needs the **OpenSubtitles Video Lookup** plugin enabled. The
  **Fill missing data** wizard uses AniDB for video files without it.
- AniDB numbers captured by the **NFO Sidecar Metadata** plugin (an `.nfo` sidecar is the small XML
  text file many tools write next to a video) are reused directly, so no title search runs.

The plugin adds no window of its own. It answers the **Fill missing data** wizard and the description
pass, and it never contacts anidb.net until one of them asks.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "AniDB Metadata" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

Version 0.1.5 and newer need SkyCD 3.0.3 or newer.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.AniDb.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.AniDb/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the contents of its `lib/` folder into a new
   folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

Releases also feed the marketplace:
[plugins.json manifest](https://skycd.github.io/SkyCD.Plugin.Metadata.AniDb/plugins.json) and
[NuGet service index](https://skycd.github.io/SkyCD.Plugin.Metadata.AniDb/index.json).

## Usage

1. Add a folder of anime episode files with **Add To List → From Folder**, or drop the folder onto the
   SkyCD window. Scanning reads what each file says about itself and makes no online request.
2. Select the files and choose **Fill missing data…**. The wizard opens and its **Fill data
   automatically** step asks every installed metadata source for the fields that are still empty.
3. AniDB searches for the series by title. It uses the entry's `Title` property when there is one, and
   the file name without its extension otherwise, so a messy release name such as
   `[SubGroup] Show Name - 07 [1080p]` needs a clean `Title` first, for example
   `Frieren: Beyond Journey's End`.
4. A single match is saved without asking. When several series share the title, the wizard lists the
   candidates for you to choose, and you can type a number straight into the **AniDB ID** box. Leaving
   that box blank skips AniDB for that file.
5. SkyCD then reads the chosen record and writes the facts it found as ordinary catalog properties:

   - `Title`: the English or main series title
   - `OriginalTitle`: the title as AniDB stores it
   - `Type`: TV series, movie, OVA and similar
   - `Episodes`: the episode count
   - `Plot`: the synopsis text
   - `Rating`: the permanent AniDB rating
   - `Year`: the year the series started
   - `Director`: the people credited with direction
   - `Studio`: the animation studio
   - `Runtime`: the length of one episode, recorded only when every standard episode shares it
   - `Cast`: the voice actors
   - `Genre`: the AniDB tags

   A field AniDB leaves empty is not written, so a short list means the source had no value, not that
   the value is zero.
6. Step through the wizard. The filled fields drop out of the review step, the rest are offered as
   empty inputs, and closing the wizard saves what you typed.
7. Read the result back in the entry properties. These keys are also the variables a description
   template can use, so [GenDesc](https://github.com/SkyCD/SkyCD.Plugin.Feature.GenDesc) can render
   `{{ Plot }}`, `{{ Director }}` and `{{ Cast }}` from what AniDB stored.

The first title search downloads the full AniDB title list once and keeps it in memory for 24 hours.
After that, requests to AniDB are spaced at least four seconds apart.

### When nothing happens

- The entry is not a video file, or its file type is unknown: it is skipped and no request is made.
- The entry has nothing that marks it as anime: it is skipped and nothing is sent.
- AniDB is unreachable, slow or offline: only that file's lookup fails, the wizard reports how many
  files could not be updated, and the remaining fields are still offered for manual entry. The catalog
  keeps the details it already had.
- AniDB answers with an error for the number you entered: the lookup is reported as rejected and the
  entry is left as it was.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.AniDb/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: install the current .NET SDK (the version this repository pins is in `global.json`).
  The test project builds against a [SkyCD](https://github.com/SkyCD/SkyCD) checkout at `main` placed
  under `.host/SkyCD`, or point the MSBuild property `SkyCDHostRoot` at an existing checkout. Restore
  requires access to the SkyCD GitHub Packages feed configured in `NuGet.Config`.
- Build and test: `dotnet build src/SkyCD.Plugin.Metadata.AniDb/SkyCD.Plugin.Metadata.AniDb.csproj -c Release`
  and `dotnet test tests/SkyCD.Plugin.Metadata.AniDb.Tests/SkyCD.Plugin.Metadata.AniDb.Tests.csproj -c Release`.
- Releases: bump `<Version>` in the project file, merge, then tag the commit as `v<version>`. GitHub
  Actions packs the plugin, publishes it to GitHub Packages and attaches the `.nupkg` to the release.

## License

[MIT](LICENSE).