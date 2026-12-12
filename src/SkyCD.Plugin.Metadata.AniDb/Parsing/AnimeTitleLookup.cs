using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyCD.Plugin.Metadata.AniDb.Parsing;

internal static class AnimeTitleLookup
{
    public static bool HasAnimeClassification(IReadOnlyDictionary<string, string> properties) =>
        bool.TryParse(properties.GetValueOrDefault("IsAnime"), out var classified) ? classified
            : HasAnimeLabel(properties.GetValueOrDefault("Type")) || HasAnimeLabel(properties.GetValueOrDefault("Genre"));

    private static bool HasAnimeLabel(string? value) =>
        value?.Split([',', ';', '|'], StringSplitOptions.TrimEntries)
            .Contains("Anime", StringComparer.OrdinalIgnoreCase) == true;
}
