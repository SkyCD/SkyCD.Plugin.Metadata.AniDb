using SkyCD.Plugin.Metadata.AniDb.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Runtime.Factories;
using Xunit;
using SkyCD.TestSupport;

namespace SkyCD.Plugin.Metadata.AniDb.Tests;

public class AniDbMetadataPluginTests
{
    private const string ApiUrl = "http://api.anidb.net:9001/httpapi?request=anime&client=skycdtest&clientver=1&protover=1&aid=";
    private static AniDbMetadataPlugin Plugin(StubMetadataHttpClient? http = null) =>
        CreateConfiguredPlugin(http ?? new StubMetadataHttpClient(""));

    internal static AniDbMetadataPlugin CreateConfiguredPlugin(SkyCD.SDK.Capabilities.Networking.IHttpClient http)
    {
        var plugin = new AniDbMetadataPlugin(http, new RecordingTranslationRegistry());
        plugin.ApplySettings(new Dictionary<string, string?> { ["client_name"] = "skycdtest", ["client_version"] = "1" });
        return plugin;
    }

    [Theory]
    [InlineData("AniDbId", "22")]
    [InlineData("ScannedAniDbId", "22")]
    public async Task CatalogLookupFetchesStoredRecordDirectly(string key, string id)
    {
        var http = new StubMetadataHttpClient(OnlineMetadataFixtures.Read("anidb-anime.xml"));
        var target = MetadataTarget.Text("Example");
        var properties = OnlineMetadataTestRequest.VideoProperties();
        properties["FileName"] = "Example.mkv";
        properties[key] = id;

        properties.Remove("ContentType");
        using var input = new MetadataGatheringInput { MimeType = "video/mp4" };
        var result = await Plugin(http)
            .GatherAsync(target, properties, input, CancellationToken.None);

        Assert.False(result.Skipped);
        Assert.Equal(ApiUrl + id, Assert.Single(http.Requested));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TitleLookupRequiresAnimeEvidence(bool? anime)
    {
        var http = new StubMetadataHttpClient(OnlineMetadataFixtures.Read("anidb-titles.xml"));
        var plugin = Plugin(http);
        var properties = new Dictionary<string, string>();
        if (anime.HasValue) properties["IsAnime"] = anime.Value.ToString();

        var results = await plugin.SuggestAsync("Neon Genesis Evangelion.mkv", properties, CancellationToken.None);

        if (anime == true)
        {
            Assert.True(Assert.Single(results).CanApplyAutomatically);
            Assert.Single(http.Requested);
        }
        else
        {
            Assert.Empty(results);
            Assert.Empty(http.Requested);
        }
    }

    [Fact]
    public async Task SuggestUsesCompressedTitleIndexAndDeduplicatesAliases()
    {
        var http = new StubMetadataHttpClient(OnlineMetadataFixtures.Read("anidb-titles.xml"), gzip: true);
        var plugin = Plugin(http);
        var properties = new Dictionary<string, string> { ["Genre"] = "Anime" };

        var results = await plugin.SuggestAsync("  crest  of the stars.mkv", properties, CancellationToken.None);
        var candidate = Assert.Single(results);
        Assert.Equal("1", candidate.ProviderId);
        Assert.True(candidate.CanApplyAutomatically);

        var ambiguous = await plugin.SuggestAsync("Eva.mkv", properties, CancellationToken.None);
        Assert.Collection(ambiguous, first => Assert.Equal("22", first.ProviderId),
            second => Assert.Equal("9999", second.ProviderId));
        Assert.All(ambiguous, match =>
        {
            Assert.True(match.IsExactTitleMatch);
            Assert.False(match.CanApplyAutomatically);
        });
        Assert.Equal("https://anidb.net/api/anime-titles.xml.gz", Assert.Single(http.Requested));
    }

    [Fact]
    public async Task CatalogLookupSkipsTitleSearchWithoutConfirmedId()
    {
        var http = new StubMetadataHttpClient("");
        var target = MetadataTarget.Text("Example");
        var properties = OnlineMetadataTestRequest.VideoProperties();
        properties["FileName"] = "Example.mkv";

        var result = await Assert.ThrowsAsync<UnsupportedLookupException>(() =>
            Plugin(http).GatherAsync(target, properties, CancellationToken.None));
        Assert.Empty(http.Requests);
    }

    [Theory]
    [InlineData("application/pdf", true)]
    [InlineData("audio/mpeg", false)]
    [InlineData("video/*", false)]
    [InlineData(null, true)]
    [InlineData(null, false)]
    public async Task GatherSkipsIneligibleFilesBeforeMakingRequests(string? contentType, bool direct)
    {
        var http = new StubMetadataHttpClient("");
        var target = direct ? MetadataTarget.Url("https://anidb.net/anime/1") : MetadataTarget.Text("Example Film");
        var properties = new Dictionary<string, object>();
        if (contentType is not null) properties["ContentType"] = contentType;

        var result = await Assert.ThrowsAsync<VideoMimeTypeRequiredException>(() =>
            Plugin(http).GatherAsync(target, properties, CancellationToken.None));
        Assert.Null(result.SourceUrl);
        Assert.Empty(http.Requests);
    }

    [Fact]
    public void StoredIdResolvesWithATitleTarget()
    {
        var request = MetadataTarget.Text("An ambiguous title");
        var properties = new Dictionary<string, string> { ["AniDbId"] = "1" };

        Assert.Equal("https://anidb.net/anime/1", Plugin().ResolveUrl(request, properties));
    }

    [Fact]
    public void UsesAnExplicitAnimeUrl()
    {
        Assert.Equal("https://anidb.net/anime/1",
            Plugin().ResolveUrl(MetadataTarget.Url("https://anidb.net/anime/1")));
    }

    [Fact]
    public void AcceptsTheMirrorHost()
    {
        Assert.Equal("https://anidb.info/anime/1",
            Plugin().ResolveUrl(MetadataTarget.Url("https://anidb.info/anime/1")));
    }

    [Fact]
    public void EmptyRequestResolvesNothing()
    {
        Assert.Null(Plugin().ResolveUrl(MetadataTarget.Text("")));
    }

    [Fact]
    public async Task DirectLookupUsesTheApiAndKeepsThePublicSourceUrl()
    {
        var http = new StubMetadataHttpClient(OnlineMetadataFixtures.Read("anidb-anime.xml"), gzip: true);
        var request = MetadataTarget.Url("https://anidb.info/anime/22");
        var properties = OnlineMetadataTestRequest.VideoProperties();
        using var cancellation = new CancellationTokenSource();

        var result = await Plugin(http).GatherAsync(request, properties, cancellation.Token);

        Assert.False(result.Skipped);
        Assert.Equal("anidb", result.SourceId);
        Assert.Equal(request.Value, result.SourceUrl);
        Assert.Equal(ApiUrl + "22", Assert.Single(http.Requested));
        var sent = Assert.Single(http.Requests);
        Assert.Equal(HttpMethod.Get, sent.Method);
        Assert.Equal(TimeSpan.FromSeconds(4), sent.Interval);
        Assert.Equal(cancellation.Token, sent.Token);
        Assert.Equal("Neon Genesis Evangelion", properties["Title"]);
        Assert.Equal("TV Series", properties["Type"]);
        Assert.Equal("26", properties["Episodes"]);
        Assert.Equal("24", properties["Runtime"]);
        Assert.Equal("Anno Hideaki", properties["Director"]);
        Assert.Equal("Gainax", properties["Studio"]);
        Assert.Equal("1995", properties["Year"]);
        Assert.Contains("giant cyborgs", Assert.IsType<string>(properties["Plot"]));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://example.com/anime/1")]
    public async Task TitleMatchWithoutAProviderRecordUrl_SkipsLookup(string? url)
    {
        var http = new StubMetadataHttpClient(OnlineMetadataFixtures.Read("anidb-titles.xml"));
        var plugin = Plugin(http);
        var target = url is null ? MetadataTarget.Text("Neon Genesis Evangelion") : MetadataTarget.Url(url);
        var properties = OnlineMetadataTestRequest.VideoProperties();
        properties["Query"] = "Neon Genesis Evangelion";

        var result = await Assert.ThrowsAsync<UnsupportedLookupException>(() =>
            plugin.GatherAsync(target, properties, CancellationToken.None));
        Assert.DoesNotContain("Title", properties.Keys);
        Assert.Empty(http.Requested);
    }

    [Fact]
    public async Task FetchConvertsFetcherFailureIntoAResult()
    {
        var result = await Assert.ThrowsAsync<LookupRequestFailedException>(() =>
            Plugin(new StubMetadataHttpClient(_ => null))
                .GatherAsync(MetadataTarget.Url("https://anidb.net/anime/1"), OnlineMetadataTestRequest.VideoProperties(), CancellationToken.None));
        Assert.Contains("HttpRequestException", result.Message);
    }

    [Fact]
    public async Task ReportsAnApiErrorReturnedWithHttpSuccess()
    {
        var http = new StubMetadataHttpClient("""<error code="302">client is not registered</error>""");
        var properties = OnlineMetadataTestRequest.VideoProperties();
        var error = await Assert.ThrowsAsync<AniDbResponseException>(() => Plugin(http)
            .GatherAsync(MetadataTarget.Url("https://anidb.net/anime/1"), properties, CancellationToken.None));

        Assert.Contains("client is not registered", error.Message);
        Assert.DoesNotContain("Title", properties.Keys);
    }

    [Fact]
    public async Task FreshInstallUsesTheRegisteredSkyCdClient()
    {
        var http = new StubMetadataHttpClient(OnlineMetadataFixtures.Read("anidb-anime.xml"));
        var plugin = new AniDbMetadataPlugin(http, new RecordingTranslationRegistry());
        plugin.ApplySettings(new Dictionary<string, string?>());
        var properties = OnlineMetadataTestRequest.VideoProperties();

        await plugin.GatherAsync(MetadataTarget.Url("https://anidb.net/anime/22"), properties, CancellationToken.None);

        Assert.Contains("client=skycd&clientver=1", Assert.Single(http.Requested));
        Assert.Equal("Neon Genesis Evangelion", properties["Title"]);
    }

    [Fact]
    public async Task IncompleteClientOverrideFailsBeforeRequest()
    {
        var http = new StubMetadataHttpClient("");
        var plugin = new AniDbMetadataPlugin(http, new RecordingTranslationRegistry());
        plugin.ApplySettings(new Dictionary<string, string?> { ["client_name"] = "custom-client" });
        await Assert.ThrowsAsync<AniDbClientRequiredException>(() => plugin
            .GatherAsync(MetadataTarget.Url("https://anidb.net/anime/1"),
                OnlineMetadataTestRequest.VideoProperties(), CancellationToken.None));
        Assert.Empty(http.Requests);
    }

    [Fact]
    public async Task DiscoveredPluginUsesTheInjectedHttpClientForTitleSearch()
    {
        var http = new StubMetadataHttpClient(OnlineMetadataFixtures.Read("anidb-titles.xml"));
        var plugin = Assert.IsType<AniDbMetadataPlugin>(OnlineMetadataDiscovery.Discover<AniDbMetadataPlugin>(http));

        var candidates = await plugin.SuggestAsync("Neon Genesis Evangelion.mkv",
            new Dictionary<string, string> { ["IsAnime"] = "true" }, CancellationToken.None);

        Assert.Equal("22", Assert.Single(candidates).ProviderId);
        Assert.Equal("https://anidb.net/api/anime-titles.xml.gz", Assert.Single(http.Requested));
    }

    [Fact]
    public void AssemblyIsDiscoveredAsAnOnlineMetadataSource()
    {
        var plugin = new DiscoveredPluginFactory().BuildFromAssembly(typeof(AniDbMetadataPlugin).Assembly);

        Assert.Equal("skycd.metadata-anidb", plugin.Id);
        var capability = Assert.IsType<AniDbMetadataPlugin>(
            Assert.Single(plugin.Capabilities.OfType<IMetadataGatherer>()));
        Assert.Equal("anidb", capability.SourceId);
        Assert.Contains("anidb.net", capability.KnownHosts);
    }
}
