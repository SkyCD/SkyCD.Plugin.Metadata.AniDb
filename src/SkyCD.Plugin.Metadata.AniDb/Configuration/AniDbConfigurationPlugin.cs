using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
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
            var content = new StackPanel();
            content.Bind(StackPanel.SpacingProperty, new DynamicResourceExtension("SkySpaceLg"));
            var overview = new StackPanel();
            overview.Bind(StackPanel.SpacingProperty, new DynamicResourceExtension("SkySpaceXs"));
            overview.Children.Add(Heading("window.options.title", "h1"));
            overview.Children.Add(Description("window.options.description"));
            content.Children.Add(overview);

            var setup = new StackPanel();
            setup.Bind(StackPanel.SpacingProperty, new DynamicResourceExtension("SkySpaceSm"));
            setup.Children.Add(Heading("window.options.connection.title", "h2"));
            setup.Children.Add(RegistrationInstructions());
            var fields = new Grid { ColumnDefinitions = new("Auto,*,*"), RowDefinitions = new("Auto,Auto") };
            fields.Bind(Grid.ColumnSpacingProperty, new DynamicResourceExtension("SkySpaceMd"));
            fields.Bind(Grid.RowSpacingProperty, new DynamicResourceExtension("SkySpaceSm"));
            AddField(fields, 0, translations.Get("window.options.connection.client_name"), settings, AniDbClientSettings.NameKey);
            AddField(fields, 1, translations.Get("window.options.connection.client_version"), settings, AniDbClientSettings.VersionKey);
            setup.Children.Add(fields);
            content.Children.Add(setup);
            return new ScrollViewer { Content = content };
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

    private TextBlock RegistrationInstructions()
    {
        const string linkMarker = "{0}";
        var instructions = translations.Get("window.options.connection.hint");
        var linkIndex = instructions.IndexOf(linkMarker, StringComparison.Ordinal);
        if (linkIndex < 0)
            return new TextBlock { Text = instructions, TextWrapping = TextWrapping.Wrap };

        var link = new HyperlinkButton
        {
            Content = translations.Get("window.options.connection.registration_link"),
            NavigateUri = new Uri("https://anidb.net/software/add"),
            Padding = default
        };
        link.Bind(HyperlinkButton.ForegroundProperty, new DynamicResourceExtension("ThemeForegroundBrush"));

        return new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Inlines =
            [
                new Run(instructions[..linkIndex]),
                new InlineUIContainer(link) { BaselineAlignment = BaselineAlignment.TextBottom },
                new Run(instructions[(linkIndex + linkMarker.Length)..])
            ]
        };
    }

    private TextBlock Heading(string key, string style)
    {
        var heading = Description(key);
        heading.Classes.Add(style);
        return heading;
    }

    private TextBlock Description(string key) =>
        new() { Text = translations.Get(key), TextWrapping = TextWrapping.Wrap };

    private static void AddField(Grid fields, int row, string label, Dictionary<string, string?> settings, string key)
    {
        var input = new TextBox { Text = settings.GetValueOrDefault(key) };
        AutomationProperties.SetName(input, label);
        input.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.TextProperty)
                settings[key] = input.Text;
        };
        var caption = new Label
        {
            Content = label,
            Target = input,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        Grid.SetRow(caption, row);
        Grid.SetRow(input, row);
        Grid.SetColumn(input, 1);
        fields.Children.Add(caption);
        fields.Children.Add(input);
    }
}
