using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.AniDb.Exceptions;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.AniDb.Sources;

internal sealed class AniDbTitleIndex(AniDbApi api)
{
    private readonly SemaphoreSlim gate = new(1);
    private ILookup<string, OnlineMetadataCandidate>? titles;
    private DateTimeOffset expiresAt;

    public async Task<IReadOnlyList<OnlineMetadataCandidate>> FindAsync(string title, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (titles is null || DateTimeOffset.UtcNow >= expiresAt)
            {
                var root = await api.ReadTitlesAsync(cancellationToken).ConfigureAwait(false);
                if (root.Name != "animetitles")
                    throw new AniDbResponseException(AniDbApi.TitleDumpUrl, root.Value);

                titles = root.Elements("anime")
                    .Where(anime => AniDbMetadataPlugin.ReadId((string?)anime.Attribute("aid")) is not null)
                    .SelectMany(anime => anime.Elements("title"), (anime, alias) =>
                        new OnlineMetadataCandidate(AniDbMetadataPlugin.ReadId((string?)anime.Attribute("aid"))!,
                            Normalize(alias.Value), null, true))
                    .ToLookup(candidate => candidate.Title, StringComparer.OrdinalIgnoreCase);
                expiresAt = DateTimeOffset.UtcNow.AddDays(1);
            }

            var matches = titles[Normalize(title)].DistinctBy(candidate => candidate.ProviderId).ToArray();
            if (matches is [var match])
                matches[0] = match with { CanApplyAutomatically = true };
            return matches;
        }
        finally
        {
            gate.Release();
        }
    }

    private static string Normalize(string title) =>
        string.Join(' ', title.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
