using QuickLook.Common.Helpers;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace QuickLook.Plugin.PrivacyMode;

public partial class PrivacyNoticePanel : UserControl
{
    private const long MaxBytes = 1024 * 1024;

    private readonly string _original = string.Empty;
    private readonly string _masked = string.Empty;
    private bool _revealed;

    public PrivacyNoticePanel(string path)
    {
        InitializeComponent();

        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length > MaxBytes)
            {
                ShowError(Text("Privacy_TooLarge", "This file is too large to preview safely."));
                return;
            }

            using var reader = new StreamReader(stream, Encoding.UTF8, true);
            // A final newline ends the last line. It is not another blank line.
            _original = TrimOneTrailingNewline(reader.ReadToEnd());
            _masked = TrimOneTrailingNewline(EnvMasker.MaskText(_original));
        }
        catch (Exception)
        {
            // Never fall back to showing unmasked contents.
            ShowError(Text("Privacy_ReadFailed", "Couldn't read this file."));
            return;
        }

        Refresh();
    }

    private void RevealButton_Click(object sender, RoutedEventArgs e)
    {
        _revealed = !_revealed;
        Refresh();
    }

    private void Refresh()
    {
        Content_.Text = _revealed ? _original : _masked;
        Banner.Text = _revealed
            ? Text("Privacy_Visible", "Values are visible")
            : Text("Privacy_Hidden", "Values are hidden");
        Banner.FontWeight = _revealed ? FontWeights.SemiBold : FontWeights.Normal;
        // An eye means "reveal". A crossed-out eye means "hide".
        EyeSlash.Visibility = _revealed ? Visibility.Visible : Visibility.Collapsed;

        var action = _revealed
            ? Text("Privacy_Hide", "Hide values")
            : Text("Privacy_Reveal", "Reveal values");
        RevealButton.ToolTip = action;
        AutomationProperties.SetName(RevealButton, action);

        var count = Content_.Text.Split('\n').Length;
        LineNumbers.Text = string.Join("\n", Enumerable.Range(1, count));
    }

    private void Content_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        // Ask the text box where its first line is, so the numbers stay level
        // with the text whatever padding QuickLook's theme adds.
        var first = Content_.GetRectFromCharacterIndex(0);
        if (!first.IsEmpty)
            Canvas.SetTop(LineNumbers, first.Top);
    }

    private void ShowError(string message)
    {
        Banner.Visibility = Visibility.Collapsed;
        Status.Text = message;
        RevealButton.Visibility = Visibility.Collapsed;
    }

    private static string TrimOneTrailingNewline(string text)
    {
        if (text.EndsWith("\r\n", StringComparison.Ordinal))
            return text.Substring(0, text.Length - 2);
        if (text.EndsWith("\n", StringComparison.Ordinal) || text.EndsWith("\r", StringComparison.Ordinal))
            return text.Substring(0, text.Length - 1);
        return text;
    }

    private static string Text(string id, string failsafe)
    {
        var file = Path.Combine(
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty,
            "Translations.config");

        return TranslationHelper.Get(id, file, failsafe: failsafe);
    }
}
