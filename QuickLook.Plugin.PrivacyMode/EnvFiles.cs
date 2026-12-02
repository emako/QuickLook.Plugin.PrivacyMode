using System;
using System.IO;

namespace QuickLook.Plugin.PrivacyMode;

/// <summary>
/// Filename rules for the environment files this plugin takes from TextViewer.
/// The file is never opened here.
/// </summary>
public static class EnvFiles
{
    public static bool IsEnvironmentFile(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        string name;
        try
        {
            name = Path.GetFileName(path);
        }
        catch (Exception)
        {
            return false;
        }

        if (!IsEnvironmentFileName(name))
            return false;

        try
        {
            return !Directory.Exists(path);
        }
        catch (Exception)
        {
            // Fail closed when the path cannot be classified.
            return true;
        }
    }

    public static bool IsEnvironmentFileName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return false;

        // .env and .envrc
        if (name.Equals(".env", StringComparison.OrdinalIgnoreCase)
            || name.Equals(".envrc", StringComparison.OrdinalIgnoreCase))
            return true;

        // .env.local, .env.production, .env.example, ...
        if (name.StartsWith(".env.", StringComparison.OrdinalIgnoreCase))
            return true;

        // production.env
        return name.EndsWith(".env", StringComparison.OrdinalIgnoreCase);
    }
}
