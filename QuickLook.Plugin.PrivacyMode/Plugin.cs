using QuickLook.Common.Helpers;
using QuickLook.Common.Plugin;
using System;
using System.IO;
using System.Windows;

namespace QuickLook.Plugin.PrivacyMode;

public sealed class Plugin : IViewer
{
    private const string ConfigDomain = "QuickLook.Plugin.PrivacyMode";
    private const string ShowFilteredKey = "ShowFiltered";

    private static readonly Size LockSize = new Size(520, 460);
    private static readonly Size FilteredSize = new Size(800, 600);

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
        // The lock is a compact card. A saved filtered preview uses the text size.
        context.PreferredSize = FilteredPreviewSaved() ? FilteredSize : LockSize;
        context.Title = SafeFileName(path);
    }

    public void View(string path, ContextObject context)
    {
        context.ViewerContent = new PrivacyNoticePanel(
            path,
            () =>
            {
                var plugin = ViewerChoice.ChooseFromHost(path);
                if (string.IsNullOrEmpty(plugin))
                    throw new InvalidOperationException("No other QuickLook viewer accepted this file.");

                PluginHelper.InvokePluginPreview(plugin, path);
            },
            FilteredPreviewSaved(),
            () => SettingHelper.Set(ShowFilteredKey, true, ConfigDomain),
            () => context.PreferredSize = FilteredSize);
        context.Title = SafeFileName(path);
        context.IsBusy = false;
    }

    public void Cleanup()
    {
        // The lock does not open the file. A filtered preview closes it as soon as it has been read.
    }

    private static bool FilteredPreviewSaved()
    {
        try
        {
            return SettingHelper.Get(ShowFilteredKey, false, ConfigDomain);
        }
        catch (Exception)
        {
            // Stay on the lock when the saved choice cannot be read.
            return false;
        }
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
