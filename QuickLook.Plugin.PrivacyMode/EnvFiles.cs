using System;
using System.IO;

namespace QuickLook.Plugin.PrivacyMode;

/// <summary>
/// Filename rules for the files this plugin claims ahead of other viewers.
/// Patterns are matched against the file name only. The file is never opened here.
/// </summary>
public static class EnvFiles
{
    /// <summary>
    /// Used when the FileNames setting is missing.
    /// <c>*</c> matches any text. Separate patterns with <c>;</c>, <c>,</c>, or a new line.
    /// </summary>
    public const string DefaultFileNames = ".env;.env.*;.envrc;*.env";

    private static readonly char[] PatternSeparators = [';', ',', '\r', '\n'];

    public static bool IsEnvironmentFile(string path)
    {
        return IsEnvironmentFile(path, DefaultFileNames);
    }

    public static bool IsEnvironmentFile(string path, string patterns)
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

        if (!IsEnvironmentFileName(name, patterns))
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
        return IsEnvironmentFileName(name, DefaultFileNames);
    }

    public static bool IsEnvironmentFileName(string name, string patterns)
    {
        if (string.IsNullOrEmpty(name))
            return false;

        patterns ??= DefaultFileNames;

        var start = 0;
        while (start <= patterns.Length)
        {
            var split = patterns.IndexOfAny(PatternSeparators, start);
            if (split < 0)
                split = patterns.Length;

            var pattern = patterns.Substring(start, split - start).Trim();
            if (pattern.Length != 0 && MatchesPattern(name, pattern))
                return true;

            if (split == patterns.Length)
                break;

            start = split + 1;
        }

        return false;
    }

    /// <summary>
    /// <paramref name="pattern"/> is a file name with <c>*</c> as the only wildcard.
    /// </summary>
    private static bool MatchesPattern(string name, string pattern)
    {
        var text = 0;
        var pat = 0;
        var star = -1;
        var matched = 0;

        while (text < name.Length)
        {
            if (pat < pattern.Length && pattern[pat] == '*')
            {
                star = pat++;
                matched = text;
            }
            else if (pat < pattern.Length && CharsEqual(pattern[pat], name[text]))
            {
                pat++;
                text++;
            }
            else if (star >= 0)
            {
                pat = star + 1;
                matched++;
                text = matched;
            }
            else
            {
                return false;
            }
        }

        while (pat < pattern.Length && pattern[pat] == '*')
            pat++;

        return pat == pattern.Length;
    }

    private static bool CharsEqual(char patternChar, char nameChar)
    {
        return char.ToUpperInvariant(patternChar) == char.ToUpperInvariant(nameChar);
    }
}
