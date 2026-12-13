using Xunit;

namespace QuickLook.Plugin.PrivacyMode.Tests;

public class EnvMaskerTests
{
    private const string M = EnvMasker.Mask;

    [Theory]
    [InlineData("API_KEY=abc123", "API_KEY=" + M)]
    [InlineData("export TOKEN = 'abc'", "export TOKEN =" + M)]
    [InlineData("EMPTY=", "EMPTY=")]
    [InlineData("ApiKey=", "ApiKey=")]
    [InlineData("databaseUrl=", "databaseUrl=")]
    [InlineData("TIMEOUT=", "TIMEOUT=")]
    [InlineData("PASSWORD=", "PASSWORD=")]
    [InlineData("# App Settings", "# App Settings")]
    [InlineData("# ===== Keys =====", "# ===== Keys =====")]
    [InlineData("# OLD_KEY=secret", "# OLD_KEY=" + M)]
    [InlineData("# db at postgres://me:secret@host/db", "# db at postgres://" + M + "@host/db")]
    [InlineData("curl -H secret", M)]
    [InlineData("c2VjcmV0S2V5=", M)]
    [InlineData("QUJDREU=", M)]
    [InlineData("PATH+=/secret/bin", "PATH+=" + M)]
    public void Single_lines(string input, string expected)
    {
        Assert.Equal(expected, Mask(input));
    }

    [Theory]
    [InlineData("A=\"one\nsecret=two\"\nB=3", "A=" + M + "\n" + M + "\nB=" + M)]
    [InlineData("A='one\nsecret\n'", "A=" + M + "\n" + M + "\n" + M)]
    [InlineData("A=one\\\nsecret=two", "A=" + M + "\n" + M)]
    [InlineData("A=-----BEGIN KEY-----\nsecret=\n-----END KEY-----", M + "\n" + M + "\n" + M)]
    [InlineData("cat <<EOF\nsecret=1\nEOF\nAFTER=1", M + "\n" + M + "\n" + M + "\nAFTER=" + M)]
    [InlineData("cat <<'EOF'\nsecret\nEOF\nNEXT=1", M + "\n" + M + "\n" + M + "\nNEXT=" + M)]
    [InlineData("# A=\"one\n# secret\"", "# A=" + M + "\n" + M)]
    [InlineData("export TOKEN=$(\n# password is hunter2\n)\nAPI_KEY=real", "export TOKEN=" + M + "\n" + M + "\n" + M + "\nAPI_KEY=" + M)]
    [InlineData("KEYS=(\n# real password hunter2\na\n)", "KEYS=" + M + "\n" + M + "\n" + M + "\n" + M)]
    [InlineData("KEY=foo\"bar\n# password is hunter2\n\"\nNEXT=1", "KEY=" + M + "\n" + M + "\n" + M + "\nNEXT=" + M)]
    [InlineData("KEY=value # see <<\nAFTER=1", "KEY=" + M + "\nAFTER=" + M)]
    [InlineData("NAME=Bob's shop\nPORT=80", "NAME=" + M + "\nPORT=" + M)]
    public void Multi_line_values_stay_hidden(string input, string expected)
    {
        Assert.Equal(expected, Mask(input));
    }

    private static string Mask(string input) =>
        EnvMasker.MaskText(input).Replace("\r\n", "\n").TrimEnd('\n');
}
