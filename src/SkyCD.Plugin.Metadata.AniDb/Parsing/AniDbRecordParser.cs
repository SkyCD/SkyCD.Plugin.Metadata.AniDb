using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace SkyCD.Plugin.Metadata.AniDb.Parsing;

internal static class AniDbRecordParser
{
    public static void Parse(XElement anime, Dictionary<string, string> facts)
    {
        var titles = anime.Element("titles")?.Elements("title").ToArray() ?? [];
        var mainTitle = titles.FirstOrDefault(title => (string?)title.Attribute("type") == "main");
        var englishTitle = titles.FirstOrDefault(title => (string?)title.Attribute("type") == "official" &&
            (string?)title.Attribute(XNamespace.Xml + "lang") == "en");
        Add(facts, "Title", (englishTitle ?? mainTitle)?.Value);
        Add(facts, "OriginalTitle", mainTitle?.Value);
        Add(facts, "Type", (string?)anime.Element("type"));
        Add(facts, "Episodes", (string?)anime.Element("episodecount"));
        Add(facts, "Plot", (string?)anime.Element("description"));
        Add(facts, "Rating", (string?)anime.Element("ratings")?.Element("permanent"));

        if (DateOnly.TryParseExact((string?)anime.Element("startdate"), "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var startDate))
            Add(facts, "Year", startDate.Year.ToString(CultureInfo.InvariantCulture));

        var creators = anime.Element("creators")?.Elements("name").ToArray() ?? [];
        Add(facts, "Director", ReadCreators(creators, "Direction", "Director"));
        Add(facts, "Studio", ReadCreators(creators, "Animation Work", "Work"));

        var lengths = anime.Element("episodes")?.Elements("episode")
            .Where(episode => (string?)episode.Element("epno")?.Attribute("type") == "1")
            .Select(episode => (string?)episode.Element("length"))
            .Distinct().ToArray();
        if (lengths is [var length])
            Add(facts, "Runtime", length);

        var actors = anime.Element("characters")?.Elements("character").Elements("seiyuu") ?? [];
        Add(facts, "Cast", string.Join(", ", actors.Select(actor => actor.Value).Distinct()));
        var tags = anime.Element("tags")?.Elements("tag").Elements("name") ?? [];
        Add(facts, "Genre", string.Join(", ", tags.Select(tag => tag.Value).Distinct()));
    }

    private static string ReadCreators(IEnumerable<XElement> creators, params string[] roles) =>
        string.Join(", ", creators.Where(creator => roles.Contains((string?)creator.Attribute("type"),
            StringComparer.OrdinalIgnoreCase)).Select(creator => creator.Value).Distinct());

    private static void Add(Dictionary<string, string> facts, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            facts[key] = value.Trim();
    }
}
