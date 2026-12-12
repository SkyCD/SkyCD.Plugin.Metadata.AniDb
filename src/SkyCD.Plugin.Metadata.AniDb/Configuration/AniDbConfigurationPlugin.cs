using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using SkyCD.Plugin.Metadata.AniDb.Sources;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Capabilities.Networking;
using SkyCD.SDK.Capabilities.Ui;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.Metadata.AniDb.Configuration;

public sealed class AniDbConfigurationPlugin(ITranslationProvider translations, IHttpClient http, IHostDialogService dialogs) : IPluginConfigurationCapability
{
    private readonly AniDbClientTest clientTest = new(new AniDbApi(http));

    internal const string PageId = "anidb-http-api";

    public IReadOnlyList<PluginConfigurationDescriptor> Configurations =>
        [new(PageId, "AniDB", translations.Get("window.options.group"), 0)];

    public Task<PluginConfigurationPage> CreatePageAsync(PluginConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var settings = new Dictionary<string, string?>(request.CurrentSettings);
        if (AniDbClientSettings.Read(settings) == AniDbClientSettings.Default)
        {
            settings[AniDbClientSettings.NameKey] = AniDbClientSettings.Default.Name;
            settings[AniDbClientSettings.VersionKey] = AniDbClientSettings.Default.Version.ToString(CultureInfo.InvariantCulture);
        }

        var lifetime = new CancellationTokenSource();
        var pageToken = lifetime.Token;
        return Task.FromResult(new PluginConfigurationPage(() =>
        {
            var content = new StackPanel();
            content.Bind(StackPanel.SpacingProperty, new DynamicResourceExtension("SkySpaceSm"));
            var fields = new Grid { ColumnDefinitions = new("Auto,*,Auto"), RowDefinitions = new("Auto,Auto") };
            fields.Bind(Grid.ColumnSpacingProperty, new DynamicResourceExtension("SkySpaceMd"));
            fields.Bind(Grid.RowSpacingProperty, new DynamicResourceExtension("SkySpaceSm"));
            var name = AddField(fields, 0, translations.Get("window.options.connection.client_name"), settings, AniDbClientSettings.NameKey);
            var version = AddField(fields, 1, translations.Get("window.options.connection.client_version"), settings, AniDbClientSettings.VersionKey);
            var test = new Button
            {
                Content = translations.Get("window.options.test.button"),
                Classes = { "text-action" },
                VerticalAlignment = VerticalAlignment.Center
            };
            var status = new TextBlock { TextWrapping = TextWrapping.Wrap, IsVisible = false };
            AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
            test.Click += async (_, _) =>
            {
                status.Text = translations.Get("window.options.test.action");
                status.IsVisible = true;
                test.IsEnabled = name.IsEnabled = version.IsEnabled = false;
                try
                {
                    var key = await clientTest.RunAsync(AniDbClientSettings.Read(settings), pageToken);
                    if (pageToken.IsCancellationRequested)
                        return;

                    status.IsVisible = false;
                    var message = translations.Get(key);
                    try
                    {
                        await dialogs.AskAsync(new QuestionRequest(
                            translations.Get("dialog.test.title"), message, QuestionButtons.Ok));
                    }
                    catch (Exception)
                    {
                        if (!pageToken.IsCancellationRequested)
                        {
                            status.Text = message;
                            status.IsVisible = true;
                        }
                    }
                }
                catch (OperationCanceledException) when (pageToken.IsCancellationRequested)
                {
                }
                finally
                {
                    if (!pageToken.IsCancellationRequested)
                        test.IsEnabled = name.IsEnabled = version.IsEnabled = true;
                }
            };
            Grid.SetRow(test, 1);
            Grid.SetColumn(test, 2);
            fields.Children.Add(test);
            content.Children.Add(fields);
            content.Children.Add(status);
            content.Children.Add(new TextBlock
            {
                Text = translations.Get("window.options.description"),
                TextWrapping = TextWrapping.Wrap
            });
            content.Children.Add(RegistrationInstructions());
            return new ScrollViewer { Content = content };
        }, token =>
        {
            token.ThrowIfCancellationRequested();
            var client = AniDbClientSettings.Read(settings);
            var accepted = new Dictionary<string, string?>(settings);
            if (client == AniDbClientSettings.Default)
            {
                accepted.Remove(AniDbClientSettings.NameKey);
                accepted.Remove(AniDbClientSettings.VersionKey);
            }

            return Task.FromResult(new PluginConfigurationResult
            {
                Success = client is not null,
                Settings = accepted,
                Error = client is null ? translations.Get("message.options.invalid_client") : null
            });
        }, () =>
        {
            lifetime.Cancel();
            lifetime.Dispose();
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

    private static TextBox AddField(Grid fields, int row, string label, Dictionary<string, string?> settings, string key)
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
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetRow(caption, row);
        Grid.SetRow(input, row);
        Grid.SetColumn(input, 1);
        fields.Children.Add(caption);
        fields.Children.Add(input);
        return input;
    }
}
