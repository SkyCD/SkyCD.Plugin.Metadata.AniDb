using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.AniDb.Configuration;
using SkyCD.Plugin.Runtime.Factories;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Localization;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Metadata.AniDb.Tests;

public sealed class AniDbConfigurationTests
{
    [Theory]
    [InlineData(null, null, true)]
    [InlineData("skycdtest", "1", true)]
    [InlineData("skycdtest", "0", false)]
    [InlineData("skycdtest", null, false)]
    [InlineData(null, "1", false)]
    public async Task OptionsValidatesTheDraft(string? name, string? version, bool expected)
    {
        var capability = new AniDbConfigurationPlugin(new TranslationStub(), new StubMetadataHttpClient(""),
            DiscoveredPluginFactory.HeadlessDialogService);
        using var page = await capability.CreatePageAsync(new PluginConfigurationRequest
        {
            ConfigurationId = AniDbConfigurationPlugin.PageId,
            CurrentSettings = new Dictionary<string, string?>
            {
                [AniDbClientSettings.NameKey] = name,
                [AniDbClientSettings.VersionKey] = version
            }
        });

        var result = await page.AcceptAsync(CancellationToken.None);
        Assert.Equal(expected, result.Success);
    }

    [Theory]
    [InlineData("""<anime id="1"><titles><title>Crest of the Stars</title></titles></anime>""", "message.test.succeeded")]
    [InlineData("<error code=\"302\">invalid client</error>", "message.test.rejected")]
    [InlineData("<anime id=\"22\" />", "message.test.failed")]
    public async Task TestChecksTheDraftClientAgainstAniDb(string response, string expected)
    {
        var http = new StubMetadataHttpClient(response);
        var probe = new AniDbClientTest(new Sources.AniDbApi(http));

        var result = await probe.RunAsync(new AniDbClientSettings("draft-client", 8), CancellationToken.None);

        Assert.Equal(expected, result);
        Assert.Contains("client=draft-client&clientver=8", Assert.Single(http.Requested));
    }

    [Fact]
    public async Task TestDoesNotSendAnUnconfiguredRequest()
    {
        var http = new StubMetadataHttpClient("");
        var probe = new AniDbClientTest(new Sources.AniDbApi(http));

        Assert.Equal("message.test.missing_client", await probe.RunAsync(null, CancellationToken.None));
        Assert.Empty(http.Requests);
    }

    [Fact]
    public void HostDiscoversOptionsAndSettingsConsumer()
    {
        var plugin = new DiscoveredPluginFactory().BuildFromAssembly(typeof(AniDbMetadataPlugin).Assembly);
        Assert.Contains(plugin.Capabilities, capability => capability is AniDbConfigurationPlugin);
        Assert.Contains(plugin.Capabilities, capability => capability is IPluginSettingsConsumer);
    }

    private sealed class TranslationStub : ITranslationProvider;
}
