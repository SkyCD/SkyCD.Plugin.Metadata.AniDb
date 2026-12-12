using SkyCD.Plugin.Metadata.AniDb.Configuration;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.Plugin.Metadata.AniDb.Exceptions;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Properties;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Capabilities.Networking;
using SkyCD.Plugin.Metadata.AniDb.Parsing;
using SkyCD.Plugin.Metadata.AniDb.Sources;

namespace SkyCD.Plugin.Metadata.AniDb;

/// <summary>Finds anime titles in the AniDB title dump and retrieves records through the AniDB HTTP API.</summary>
public sealed class AniDbMetadataPlugin : IProvidesMetadataSuggestions, IPluginSettingsConsumer
{
    /// <summary>Stable source id shared with saved GenDesc settings and template variables.</summary>
    public const string SourceIdValue = "anidb";

    private static readonly string[] Hosts = ["anidb.net", "anidb.info"];

    private readonly AniDbApi api;
    private readonly AniDbTitleIndex titleIndex;
    private volatile AniDbClientSettings? clientSettings = AniDbClientSettings.Default;

    public AniDbMetadataPlugin(IHttpClient http, ITranslationRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(http);
        api = new(http);
        titleIndex = new(api);
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(AniDbMetadataPlugin).Assembly,
            "SkyCD.Plugin.Metadata.AniDb.Translations."));
    }

    public void ApplySettings(IReadOnlyDictionary<string, string?> settings) =>
        clientSettings = AniDbClientSettings.Read(settings);

    public string SourceId => SourceIdValue;

    public string DisplayName => "AniDB";

    public IReadOnlyList<string> KnownHosts => Hosts;

    public string ProviderIdProperty => "AniDbId";

    public Task<IReadOnlyList<OnlineMetadataCandidate>> SuggestAsync(string fileName,
        IReadOnlyDictionary<string, string> properties, CancellationToken cancellationToken)
    {
        var title = properties.TryGetValue("Title", out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : Path.GetFileNameWithoutExtension(fileName);
        if (ReadId(properties.GetValueOrDefault("ScannedAniDbId")) is { } scannedId)
            return Task.FromResult<IReadOnlyList<OnlineMetadataCandidate>>([new(scannedId, title, null, false)]);

        if (string.IsNullOrWhiteSpace(title) || !AnimeTitleLookup.HasAnimeClassification(properties))
            return Task.FromResult<IReadOnlyList<OnlineMetadataCandidate>>([]);

        return titleIndex.FindAsync(title, cancellationToken);
    }

    internal string? ResolveUrl(MetadataTarget target, IDictionary<string, string>? properties = null)
    {
        if (target.Kind == MetadataTargetKind.Url && MetadataTarget.MatchesHost(target.Value, Hosts) &&
            ReadPathId(new Uri(target.Value!)) is not null)
        {
            return target.Value;
        }

        return (ReadStoredId(properties, "AniDbId") ?? ReadStoredId(properties, "ScannedAniDbId")) is { } id
            ? $"https://anidb.net/anime/{id}"
            : null;
    }

    public Task<MetadataGatheringResult> GatherAsync(MetadataTarget target, IDictionary<string, object> properties,
        CancellationToken cancellationToken) =>
        GatherAsync(target, properties, null, cancellationToken);

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target, IDictionary<string, object> properties,
        MetadataGatheringInput? input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        cancellationToken.ThrowIfCancellationRequested();
        var mimeType = input?.MimeType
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
        var url = ResolveUrl(target, textProperties) ?? throw new UnsupportedLookupException();
        if (clientSettings is not { } client)
            throw new AniDbClientRequiredException(url);

        var id = ReadPathId(new Uri(url))!;
        try
        {
            var anime = await api.ReadAnimeAsync(client.Name, client.Version, id, cancellationToken).ConfigureAwait(false);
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
}
