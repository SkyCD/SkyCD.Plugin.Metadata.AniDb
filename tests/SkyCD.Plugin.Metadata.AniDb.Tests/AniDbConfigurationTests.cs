using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.AniDb.Configuration;
using SkyCD.Plugin.Runtime.Factories;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Localization;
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
        var capability = new AniDbConfigurationPlugin(new TranslationStub());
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

    [Fact]
    public void HostDiscoversOptionsAndSettingsConsumer()
    {
        var plugin = new DiscoveredPluginFactory().BuildFromAssembly(typeof(AniDbMetadataPlugin).Assembly);
        Assert.Contains(plugin.Capabilities, capability => capability is AniDbConfigurationPlugin);
        Assert.Contains(plugin.Capabilities, capability => capability is IPluginSettingsConsumer);
    }

    private sealed class TranslationStub : ITranslationProvider;
}
