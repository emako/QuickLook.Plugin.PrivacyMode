using System.IO;
using System.Linq;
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
        var quote = '\0';      // inside a quoted value that spans lines
        var inKeyBlock = false; // inside -----BEGIN ... -----END
        var continued = false;  // previous line ended with a backslash
        var heredoc = false;    // after "<<", everything stays hidden

        using var reader = new StringReader(text ?? string.Empty);
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            var hidden = quote != '\0' || inKeyBlock || continued || heredoc;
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
                    // A mixed-case "name" with nothing after "=" may be a pasted base64 secret.
                    var name = match.Groups[2].Value;
                    shown = name.Any(char.IsUpper) && name.Any(char.IsLower) ? Mask : line;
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

            continued = Scan(scan, ref quote) && !isComment;

            if (!isComment && scan.Contains("<<"))
                heredoc = true;

            output.AppendLine(shown);
        }

        return output.ToString();
    }

    /// <summary>
    /// Tracks open quotes. Returns true when the text ends with a line-continuation backslash.
    /// </summary>
    private static bool Scan(string text, ref char quote)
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
            else if ((c == '"' || c == '\'' || c == '`')
                     && (i == 0 || " \t=:([{,+\"'`".IndexOf(text[i - 1]) >= 0))
            {
                // An apostrophe inside a word, such as Bob's, does not open a quote.
                quote = c;
            }
            else if (c == '#' && (i == 0 || char.IsWhiteSpace(text[i - 1])))
            {
                break;
            }
        }

        return false;
    }
}
