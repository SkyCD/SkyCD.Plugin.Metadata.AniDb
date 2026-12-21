using SkyCD.SDK.Localization;
using SkyCD.SDK.Networking;
using SkyCD.Plugin.Metadata.AniDb.Exceptions;
using SkyCD.SDK.Database.Catalog.Properties;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Scanning.Metadata.Gathering;
using SkyCD.SDK.Scanning.Metadata.Suggestions;
using SkyCD.Plugin.Metadata.AniDb.Parsing;
using SkyCD.Plugin.Metadata.AniDb.Sources;

namespace SkyCD.Plugin.Metadata.AniDb;

/// <summary>Finds anime titles in the AniDB title dump and retrieves records through the AniDB HTTP API.</summary>
public sealed class AniDbMetadataPlugin : IMetadataSuggestionsCapability
{
    /// <summary>Stable source id shared with saved GenDesc settings and template variables.</summary>
    public const string SourceIdValue = "anidb";

    private static readonly string[] Hosts = ["anidb.net", "anidb.info"];

    private readonly AniDbApi api;
    private readonly AniDbTitleIndex titleIndex;

    public AniDbMetadataPlugin(IHttpClientService http, ITranslationService registry)
    {
        ArgumentNullException.ThrowIfNull(http);
        api = new(http);
        titleIndex = new(api);
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(AniDbMetadataPlugin).Assembly,
            "SkyCD.Plugin.Metadata.AniDb.Translations."));
    }

    public string SourceId => SourceIdValue;

    public string DisplayName => "AniDB";

    public IReadOnlyList<string> KnownHosts => Hosts;

    public string ProviderIdProperty => "AniDbId";

    public Task<IReadOnlyList<MetadataSuggestion>> SuggestAsync(string fileName,
        IReadOnlyDictionary<string, string> properties, CancellationToken cancellationToken)
    {
        var title = properties.TryGetValue("Title", out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : Path.GetFileNameWithoutExtension(fileName);
        if (ReadId(properties.GetValueOrDefault("ScannedAniDbId")) is { } scannedId)
            return Task.FromResult<IReadOnlyList<MetadataSuggestion>>([new(scannedId, title, null, false)]);

        if (string.IsNullOrWhiteSpace(title) || !AnimeTitleLookup.HasAnimeClassification(properties))
            return Task.FromResult<IReadOnlyList<MetadataSuggestion>>([]);

        return titleIndex.FindAsync(title, cancellationToken);
    }

    internal string? ResolveUrl(MetadataGatheringInput input, IDictionary<string, string>? properties = null)
    {
        if (MatchesHost(input.Path, Hosts) &&
            ReadPathId(new Uri(input.Path!)) is not null)
        {
            return input.Path;
        }

        return (ReadStoredId(properties, "AniDbId") ?? ReadStoredId(properties, "ScannedAniDbId")) is { } id
            ? $"https://anidb.net/anime/{id}"
            : null;
    }

    public async Task<MetadataGatheringResult> GatherAsync(MetadataGatheringInput input, IDictionary<string, object> properties,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();
        var mimeType = input.MimeType
                       ?? (properties.TryGetValue(KnownPropertyKeys.MimeType, out var publishedMime) ? publishedMime as string : null)
                       ?? (properties.TryGetValue("ContentType", out var legacyMime) ? legacyMime as string : null);
        if (!MediaTypeHeaderValue.TryParse(mimeType, out var contentType) ||
            contentType.MediaType is not { } mediaType ||
            !mediaType.StartsWith("video/", StringComparison.OrdinalIgnoreCase) ||
            mediaType.AsSpan("video/".Length).Contains('*'))
        {
            throw new VideoMimeTypeRequiredException();
        }

        var textProperties = properties.Where(pair => pair.Value is string)
            .ToDictionary(pair => pair.Key, pair => (string)pair.Value, StringComparer.OrdinalIgnoreCase);
        var url = ResolveUrl(input, textProperties) ?? throw new UnsupportedLookupException();
        var id = ReadPathId(new Uri(url))!;
        try
        {
            var anime = await api.ReadAnimeAsync(id, cancellationToken).ConfigureAwait(false);
            if (anime.Name != "anime" || ReadId((string?)anime.Attribute("id")) != id)
                throw new AniDbResponseException(url, anime.Name == "error" ? anime.Value.Trim() : string.Empty);

            var facts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            AniDbRecordParser.Parse(anime, facts);
            if (facts.Count == 0)
                throw new MissingDetailFactsException(url);

            foreach (var (key, value) in facts)
                properties[key] = value;

            return MetadataGatheringResult.Success(SourceId, url);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is not MetadataLookupException)
        {
            throw new LookupRequestFailedException(url, exception);
        }
    }

    private static string? ReadStoredId(IDictionary<string, string>? properties, string key) =>
        properties?.TryGetValue(key, out var value) == true ? ReadId(value) : null;

    internal static string? ReadId(string? value) =>
        int.TryParse(value?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id.ToString(CultureInfo.InvariantCulture)
            : null;

    private static string? ReadPathId(Uri uri) =>
        uri.AbsolutePath.StartsWith("/anime/", StringComparison.OrdinalIgnoreCase)
            ? ReadId(uri.AbsolutePath["/anime/".Length..].TrimEnd('/'))
            : null;

    private static bool MatchesHost(string? url, string[] hosts)
    {
        if (url is null || !Flurl.Url.IsValid(url)) return false;
        var parsed = new Uri(url);
        return (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps) &&
            hosts.Any(host => parsed.Host.Equals(host, StringComparison.OrdinalIgnoreCase) ||
                parsed.Host.EndsWith("." + host, StringComparison.OrdinalIgnoreCase));
    }
}
