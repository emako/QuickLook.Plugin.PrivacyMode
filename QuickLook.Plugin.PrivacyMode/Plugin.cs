using QuickLook.Common.Helpers;
using QuickLook.Common.Plugin;
using System;
using System.IO;
using System.Windows;

namespace QuickLook.Plugin.PrivacyMode;

public sealed class Plugin : IViewer
{
    private const string ConfigDomain = "QuickLook.Plugin.PrivacyMode";
    private const string TextViewerPlugin = "QuickLook.Plugin.TextViewer";

    /// <summary>
    /// TextViewer is -5 and accepts every text file. Stay above it, and above
    /// the usual priority-0 viewers, so this gate is selected for environment files.
    /// </summary>
    public int Priority => 1;

    public void Init()
    {
    }

    public bool CanHandle(string path)
    {
        if (!EnvFiles.IsEnvironmentFile(path, FileNames()))
            return false;

        try
        {
            return SettingHelper.Get("Enabled", true, ConfigDomain);
        }
        catch (Exception)
        {
            // An environment file stays behind the gate when settings cannot be read.
            return true;
        }
    }

    public void Prepare(string path, ContextObject context)
    {
        // Compact card. The text viewer size is applied only after the handoff.
        context.PreferredSize = new Size(480, 360);
        context.Title = SafeFileName(path);
    }

    public void View(string path, ContextObject context)
    {
        context.ViewerContent = new PrivacyNoticePanel(path, () =>
            PluginHelper.InvokePluginPreview(TextViewerPlugin, path));
        context.Title = SafeFileName(path);
        context.IsBusy = false;
    }

    public void Cleanup()
    {
        // The notice never opens the file, so there is nothing to release.
    }

    private static string FileNames()
    {
        try
        {
            return SettingHelper.Get("FileNames", EnvFiles.DefaultFileNames, ConfigDomain)
                ?? EnvFiles.DefaultFileNames;
        }
        catch (Exception)
        {
            // Keep the built-in names when settings cannot be read.
            return EnvFiles.DefaultFileNames;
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
}
