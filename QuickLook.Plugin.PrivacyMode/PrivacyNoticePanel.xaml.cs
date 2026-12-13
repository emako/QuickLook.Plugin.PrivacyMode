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

    private readonly string _path;
    private readonly Action _turnOff;
    private readonly Action _rememberFiltered;
    private readonly Action _expand;
    private string _original = string.Empty;
    private string _masked = string.Empty;
    private bool _revealed;
    private bool _turnedOff;
    private bool _loaded;

    public PrivacyNoticePanel(string path, Action turnOff, bool startFiltered, Action rememberFiltered, Action expand)
    {
        _path = path;
        _turnOff = turnOff ?? throw new ArgumentNullException(nameof(turnOff));
        _rememberFiltered = rememberFiltered ?? throw new ArgumentNullException(nameof(rememberFiltered));
        _expand = expand ?? throw new ArgumentNullException(nameof(expand));

        InitializeComponent();

        Heading.Text = Text("Privacy_Heading", "Privacy mode");
        Message.Text = Text("Privacy_Message", "This file may contain private data. QuickLook will not show its contents.");
        TryFilterButton.Content = Text("Privacy_TryFilter", "Try filtered preview");
        RememberCheck.Content = Text("Privacy_RememberFiltered", "Remember, and filter next time");
        var turnOffText = Text("Privacy_TurnOff", "Turn off privacy mode");
        LockTurnOffButton.Content = turnOffText;
        FilteredTurnOffButton.Content = turnOffText;

        var name = SafeFileName(path);
        FileNameText.Text = name;
        FileNameText.ToolTip = name;

        if (startFiltered)
            ShowFiltered(resize: false);
    }

    private void TryFilterButton_Click(object sender, RoutedEventArgs e)
    {
        var saveFailed = false;
        if (RememberCheck.IsChecked == true)
        {
            try
            {
                _rememberFiltered();
            }
            catch (Exception)
            {
                // Still show the filtered preview. The choice can be saved again next time.
                saveFailed = true;
            }
        }

        ShowFiltered(resize: true);

        if (saveFailed)
            ShowHint(Text("Privacy_SaveFailed", "Couldn't save this choice."));
    }

    private void TurnOffButton_Click(object sender, RoutedEventArgs e)
    {
        if (_turnedOff)
            return;

        _turnedOff = true;
        LockTurnOffButton.IsEnabled = false;
        FilteredTurnOffButton.IsEnabled = false;

        try
        {
            _turnOff();
        }
        catch (Exception)
        {
            // Keep the preview up so the click can be tried again.
        }

        if (PresentationSource.FromVisual(this) != null)
        {
            _turnedOff = false;
            LockTurnOffButton.IsEnabled = true;
            FilteredTurnOffButton.IsEnabled = true;
            ShowHint(Text("Privacy_HandoffFailed", "Couldn't open this file in another viewer."));
        }
    }

    private void RevealButton_Click(object sender, RoutedEventArgs e)
    {
        _revealed = !_revealed;
        Refresh();
    }

    private void ShowFiltered(bool resize)
    {
        if (resize)
            _expand();

        LockView.Visibility = Visibility.Collapsed;
        FilteredView.Visibility = Visibility.Visible;

        if (_loaded)
            return;

        _loaded = true;
        LoadFile();
    }

    private void LoadFile()
    {
        try
        {
            using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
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

    private void ShowHint(string message)
    {
        var hint = FilteredView.Visibility == Visibility.Visible ? FilteredHint : LockHint;
        hint.Text = message;
        hint.Visibility = Visibility.Visible;
    }

    private static string TrimOneTrailingNewline(string text)
    {
        if (text.EndsWith("\r\n", StringComparison.Ordinal))
            return text.Substring(0, text.Length - 2);
        if (text.EndsWith("\n", StringComparison.Ordinal) || text.EndsWith("\r", StringComparison.Ordinal))
            return text.Substring(0, text.Length - 1);
        return text;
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
