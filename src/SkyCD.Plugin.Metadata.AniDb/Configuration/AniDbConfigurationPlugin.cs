using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.AniDb.Sources;
using SkyCD.Plugin.Metadata.AniDb.Views;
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
            var view = new AniDbSettingsView(translations, settings);
            var name = view.ClientName;
            var version = view.ClientVersion;
            var test = view.TestConnection;
            var status = view.Status;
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
            return view;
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
}
