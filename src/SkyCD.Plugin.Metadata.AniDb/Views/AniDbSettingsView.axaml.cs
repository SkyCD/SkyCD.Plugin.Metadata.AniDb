using System;
using System.Collections.Generic;
using Avalonia.Automation;
using Avalonia.Controls;
using SkyCD.Plugin.Metadata.AniDb.Configuration;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.Metadata.AniDb.Views;

internal sealed partial class AniDbSettingsView : ScrollViewer
{
    protected override Type StyleKeyOverride => typeof(ScrollViewer);

    internal AniDbSettingsView(ITranslationProvider translations, Dictionary<string, string?> settings)
    {
        InitializeComponent();
        InitializeField(ClientName, ClientNameLabel, settings, AniDbClientSettings.NameKey,
            translations.Get("window.options.connection.client_name"));
        InitializeField(ClientVersion, ClientVersionLabel, settings, AniDbClientSettings.VersionKey,
            translations.Get("window.options.connection.client_version"));
        TestConnection.Content = translations.Get("window.options.test.button");
        Description.Text = translations.Get("window.options.description");

        const string linkMarker = "{0}";
        var instructions = translations.Get("window.options.connection.hint");
        var linkIndex = instructions.IndexOf(linkMarker, StringComparison.Ordinal);
        RegistrationLink.IsVisible = linkIndex >= 0;
        RegistrationBefore.Text = linkIndex < 0 ? instructions : instructions[..linkIndex];
        if (linkIndex >= 0)
        {
            RegistrationLink.Content = translations.Get("window.options.connection.registration_link");
            RegistrationAfter.Text = instructions[(linkIndex + linkMarker.Length)..];
        }
    }

    private static void InitializeField(TextBox input, Label caption, Dictionary<string, string?> settings,
        string key, string label)
    {
        input.Text = settings.GetValueOrDefault(key);
        caption.Content = label;
        AutomationProperties.SetName(input, label);
        input.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.TextProperty)
                settings[key] = input.Text;
        };
    }
}
