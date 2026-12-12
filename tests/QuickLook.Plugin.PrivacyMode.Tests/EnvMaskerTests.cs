using Xunit;

namespace QuickLook.Plugin.PrivacyMode.Tests;

public class EnvMaskerTests
{
    private const string M = EnvMasker.Mask;

    [Theory]
    [InlineData("API_KEY=abc123", "API_KEY=" + M)]
    [InlineData("export TOKEN = 'abc'", "export TOKEN =" + M)]
    [InlineData("EMPTY=", "EMPTY=")]
    [InlineData("# App Settings", "# App Settings")]
    [InlineData("# ===== Keys =====", "# ===== Keys =====")]
    [InlineData("# OLD_KEY=secret", "# OLD_KEY=" + M)]
    [InlineData("# db at postgres://me:secret@host/db", "# db at postgres://" + M + "@host/db")]
    [InlineData("curl -H secret", M)]
    [InlineData("c2VjcmV0S2V5=", M)]
    public void Single_lines(string input, string expected)
    {
        Assert.Equal(expected, EnvMasker.MaskText(input).TrimEnd('\r', '\n'));
    }

    [Theory]
    [InlineData("A=\"one\nsecret=two\"\nB=3")]
    [InlineData("A='one\nsecret\n'")]
    [InlineData("A=one\\\nsecret=two")]
    [InlineData("A=-----BEGIN KEY-----\nsecret=\n-----END KEY-----")]
    [InlineData("cat <<EOF\nsecret=1\nEOF")]
    [InlineData("# A=\"one\n# secret\"")]
    public void Multi_line_values_stay_hidden(string input)
    {
        Assert.DoesNotContain("secret", EnvMasker.MaskText(input));
    }

    [Fact]
    public void Apostrophe_in_a_word_does_not_hide_later_names()
    {
        Assert.Contains("PORT=" + M, EnvMasker.MaskText("NAME=Bob's shop\nPORT=80"));
    }
}
