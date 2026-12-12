using System.Collections.Generic;
using System.Globalization;

namespace SkyCD.Plugin.Metadata.AniDb.Configuration;

internal sealed record AniDbClientSettings(string Name, int Version)
{
    internal const string NameKey = "client_name";
    internal const string VersionKey = "client_version";

    internal static AniDbClientSettings Default { get; } = new("skycd", 1);

    internal static AniDbClientSettings? Read(IReadOnlyDictionary<string, string?> settings)
    {
        var name = settings.GetValueOrDefault(NameKey)?.Trim();
        var version = settings.GetValueOrDefault(VersionKey)?.Trim();
        if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(version))
            return Default;
        return !string.IsNullOrEmpty(name) &&
            int.TryParse(version, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0
            ? new(name, number)
            : null;
    }
}
