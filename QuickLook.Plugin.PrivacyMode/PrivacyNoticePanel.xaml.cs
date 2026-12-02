using QuickLook.Common.Helpers;
using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace QuickLook.Plugin.PrivacyMode;

public partial class PrivacyNoticePanel : UserControl
{
    private readonly Action _turnOff;
    private bool _turnedOff;

    public PrivacyNoticePanel(string path, Action turnOff)
    {
        _turnOff = turnOff ?? throw new ArgumentNullException(nameof(turnOff));

        InitializeComponent();

        Heading.Text = Text("Privacy_Heading", "Privacy mode");
        Message.Text = Text("Privacy_Message", "This file may contain private data. QuickLook will not show its contents.");
        TurnOffButton.Content = Text("Privacy_TurnOff", "Turn off privacy mode");

        var name = SafeFileName(path);
        FileNameText.Text = name;
        FileNameText.ToolTip = name;
    }

    private void TurnOffButton_Click(object sender, RoutedEventArgs e)
    {
        if (_turnedOff)
            return;

        _turnedOff = true;
        TurnOffButton.IsEnabled = false;

        try
        {
            _turnOff();
        }
        catch (Exception)
        {
            // Keep the notice up so the click can be tried again.
        }

        if (PresentationSource.FromVisual(this) != null)
        {
            _turnedOff = false;
            TurnOffButton.IsEnabled = true;
            Hint.Text = Text("Privacy_HandoffFailed", "Couldn't open this file in the text viewer.");
            Hint.Visibility = Visibility.Visible;
        }
    }

    private static string SafeFileName(string path)
    {
        if (string.IsNullOrEmpty(path))
            return string.Empty;

        try
        {
            return Path.GetFileName(path);
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    private static string Text(string id, string failsafe)
    {
        var file = Path.Combine(
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty,
            "Translations.config");

        return TranslationHelper.Get(id, file, failsafe: failsafe);
    }
}
