using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace QuickLook.Plugin.PrivacyMode;

/// <summary>
/// Hides the values in an environment file. When a line is not clearly safe,
/// the whole line is hidden. The mask has a fixed length so it does not leak
/// how long a value is.
/// </summary>
public static class EnvMasker
{
    public const string Mask = "********";

    // Group 1: everything up to "=". Group 2: the variable name. Group 3: the value.
    private static readonly Regex Assignment =
        new(@"^(\s*(?:export\s+)?([A-Za-z_][A-Za-z0-9_.\-]*)\s*\+?=(?!=))(.*)$");

    // "name=value" written inside a comment.
    private static readonly Regex CommentValue =
        new(@"[A-Za-z0-9_\]""']\s*=\s*(?=[^=\s])");

    // The user:password part of a URL.
    private static readonly Regex UrlLogin = new(@"(?<=://)[^/\s]*@");

    public static string MaskText(string text)
    {
        var output = new StringBuilder();
        var quote = '\0';       // inside a quoted value that spans lines
        var parenDepth = 0;     // inside $(...), (...), or KEY=(...)
        var inKeyBlock = false; // inside -----BEGIN ... -----END
        var continued = false;  // previous line ended with a backslash
        string heredoc = null;  // delimiter after "<<"; "" means the rest of the file stays hidden
        var heredocTabs = false;

        using var reader = new StringReader(text ?? string.Empty);
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            if (heredoc != null)
            {
                if (line.Contains("-----BEGIN"))
                    inKeyBlock = true;

                var closed = heredoc.Length != 0 && ClosesHeredoc(line, heredoc, heredocTabs);
                if (line.Contains("-----END"))
                    inKeyBlock = false;
                if (closed)
                    heredoc = null;

                output.AppendLine(line.Length == 0 ? line : Mask);
                continue;
            }

            var hidden = quote != '\0' || parenDepth > 0 || inKeyBlock || continued;
            var trimmed = line.TrimStart();
            var isComment = !hidden && trimmed.StartsWith("#");
            var scan = string.Empty; // the part that may open or close a quote
            string shown;

            if (hidden)
            {
                shown = line.Length == 0 ? line : Mask;
                scan = line;
            }
            else if (trimmed.Length == 0)
            {
                shown = line;
            }
            else if (isComment)
            {
                var commented = Assignment.Match(trimmed.TrimStart('#'));
                if (commented.Success)
                    scan = commented.Groups[3].Value;

                var value = CommentValue.Match(line);
                shown = value.Success ? line.Substring(0, value.Index + value.Length) + Mask : line;
                shown = UrlLogin.Replace(shown, Mask + "@");
            }
            else
            {
                var match = Assignment.Match(line);
                if (!match.Success)
                {
                    shown = Mask;
                    scan = line;
                }
                else if (match.Groups[3].Value.Trim().Length == 0)
                {
                    var name = match.Groups[2].Value;
                    shown = IsVariableName(name) ? line : Mask;
                }
                else
                {
                    shown = match.Groups[1].Value + Mask;
                    scan = match.Groups[3].Value;
                }
            }

            if (line.Contains("-----BEGIN"))
            {
                inKeyBlock = true;
                shown = Mask;
            }

            if (line.Contains("-----END"))
                inKeyBlock = false;

            continued = Scan(scan, ref quote, ref parenDepth, ref heredoc, ref heredocTabs) && !isComment;
            output.AppendLine(shown);
        }

        return output.ToString();
    }

    /// <summary>
    /// An empty assignment keeps its name when it is a variable. A pasted token
    /// such as base64 with one "=" is hidden, including the left-hand side.
    /// </summary>
    private static bool IsVariableName(string name)
    {
        if (name.IndexOf('_') >= 0 || name.IndexOf('.') >= 0 || name.IndexOf('-') >= 0)
            return true;

        var hasUpper = false;
        var hasLower = false;
        var hasDigit = false;
        var consonantRun = 0;
        var longestConsonantRun = 0;
        foreach (var c in name)
        {
            if (char.IsDigit(c))
            {
                hasDigit = true;
                consonantRun = 0;
                continue;
            }

            if (char.IsUpper(c))
                hasUpper = true;
            else if (char.IsLower(c))
                hasLower = true;

            if ("aeiouAEIOU".IndexOf(c) >= 0)
                consonantRun = 0;
            else
            {
                consonantRun++;
                if (consonantRun > longestConsonantRun)
                    longestConsonantRun = consonantRun;
            }
        }

        // c2VjcmV0S2V5= is a token, not camelCase.
        if (hasUpper && hasLower && hasDigit)
            return false;

        // QUJDREU= is valid base64. TIMEOUT= and PASSWORD= are names.
        var padded = name.Length + 1;
        if (!hasDigit && hasUpper != hasLower && padded >= 8 && padded % 4 == 0 && longestConsonantRun >= 3)
            return false;

        return true;
    }

    private static bool ClosesHeredoc(string line, string delimiter, bool stripTabs)
    {
        var candidate = stripTabs ? line.TrimStart('\t') : line;
        return candidate == delimiter;
    }

    /// <summary>
    /// Tracks quotes, parentheses, and heredocs. Returns true when the text
    /// ends with a line-continuation backslash. Sets <paramref name="heredoc"/>
    /// when an unquoted <c>&lt;&lt;</c> starts a heredoc; an empty delimiter
    /// never closes.
    /// </summary>
    private static bool Scan(string text, ref char quote, ref int parenDepth, ref string heredoc, ref bool heredocTabs)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];

            if (quote != '\0')
            {
                if (c == '\\' && quote != '\'')
                    i++;
                else if (c == quote)
                    quote = '\0';
            }
            else if (c == '\\')
            {
                if (i == text.Length - 1)
                    return true;
                i++;
            }
            else if (c == '"' || c == '`')
            {
                // A quote can open in the middle of a word: foo"bar
                quote = c;
            }
            else if (c == '\'' && (i == 0 || " \t=:([{,+\"'`".IndexOf(text[i - 1]) >= 0))
            {
                // An apostrophe inside a word, such as Bob's, does not open a quote.
                quote = c;
            }
            else if (c == '(')
            {
                parenDepth++;
            }
            else if (c == ')' && parenDepth > 0)
            {
                parenDepth--;
            }
            else if (c == '<' && i + 1 < text.Length && text[i + 1] == '<')
            {
                if (i + 2 < text.Length && text[i + 2] == '<')
                {
                    i += 2;
                    continue;
                }

                if (heredoc == null && TryReadHeredoc(text, i + 2, out var delimiter, out var stripTabs, out var next))
                {
                    heredoc = delimiter;
                    heredocTabs = stripTabs;
                    i = next - 1;
                }
            }
            else if (c == '#' && (i == 0 || char.IsWhiteSpace(text[i - 1])))
            {
                break;
            }
        }

        return false;
    }

    /// <summary>
    /// Reads the delimiter after the two characters of <c>&lt;&lt;</c>.
    /// <paramref name="start"/> is the index just past those two characters.
    /// </summary>
    private static bool TryReadHeredoc(string text, int start, out string delimiter, out bool stripTabs, out int next)
    {
        var i = start;
        stripTabs = false;
        if (i < text.Length && text[i] == '-')
        {
            stripTabs = true;
            i++;
        }

        while (i < text.Length && (text[i] == ' ' || text[i] == '\t'))
            i++;

        if (i < text.Length && (text[i] == '\'' || text[i] == '"'))
        {
            var q = text[i];
            var end = text.IndexOf(q, i + 1);
            if (end < 0)
            {
                delimiter = string.Empty;
                next = text.Length;
                return true;
            }

            delimiter = text.Substring(i + 1, end - i - 1);
            next = end + 1;
            return true;
        }

        var word = i;
        while (word < text.Length && (char.IsLetterOrDigit(text[word]) || text[word] == '_'))
            word++;

        delimiter = word == i ? string.Empty : text.Substring(i, word - i);
        next = word;
        return true;
    }
}
