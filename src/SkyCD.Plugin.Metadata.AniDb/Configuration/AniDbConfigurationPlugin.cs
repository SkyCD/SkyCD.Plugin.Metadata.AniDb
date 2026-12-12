using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.MarkupExtensions;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.Metadata.AniDb.Configuration;

public sealed class AniDbConfigurationPlugin(ITranslationProvider translations) : IPluginConfigurationCapability
{
    internal const string PageId = "anidb-http-api";

    public IReadOnlyList<PluginConfigurationDescriptor> Configurations =>
        [new(PageId, "AniDB", translations.Get("window.options.group"), 0)];

    public Task<PluginConfigurationPage> CreatePageAsync(PluginConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var settings = new Dictionary<string, string?>(request.CurrentSettings);
        return Task.FromResult(new PluginConfigurationPage(() =>
        {
            var fields = new StackPanel();
            fields.Bind(StackPanel.SpacingProperty, new DynamicResourceExtension("SkySpaceSm"));
            fields.Children.Add(new TextBlock
            {
                Text = translations.Get("window.options.registration_hint"),
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            });
            AddField(fields, translations.Get("window.options.client_name"), settings, AniDbClientSettings.NameKey);
            AddField(fields, translations.Get("window.options.client_version"), settings, AniDbClientSettings.VersionKey);
            return fields;
        }, token =>
        {
            token.ThrowIfCancellationRequested();
            var blank = string.IsNullOrWhiteSpace(settings.GetValueOrDefault(AniDbClientSettings.NameKey)) &&
                string.IsNullOrWhiteSpace(settings.GetValueOrDefault(AniDbClientSettings.VersionKey));
            var valid = blank || AniDbClientSettings.Read(settings) is not null;
            return Task.FromResult(new PluginConfigurationResult
            {
                Success = valid,
                Settings = new Dictionary<string, string?>(settings),
                Error = valid ? null : translations.Get("message.options.invalid_client")
            });
        }));
    }

    private static void AddField(StackPanel panel, string label, Dictionary<string, string?> settings, string key)
    {
        var input = new TextBox { Text = settings.GetValueOrDefault(key) };
        AutomationProperties.SetName(input, label);
        input.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.TextProperty)
                settings[key] = input.Text;
        };
        panel.Children.Add(new Label { Content = label, Target = input });
        panel.Children.Add(input);
    }
}
