using System;
using System.IO;
using Xunit;

namespace QuickLook.Plugin.PrivacyMode.Tests;

public class EnvFilesTests
{
    [Theory]
    [InlineData(".env", true)]
    [InlineData(".ENV", true)]
    [InlineData(".Env", true)]
    [InlineData(".env.local", true)]
    [InlineData(".env.production", true)]
    [InlineData(".env.example", true)]
    [InlineData(".envrc", true)]
    [InlineData(".ENVRC", true)]
    [InlineData("production.env", true)]
    [InlineData("Production.ENV", true)]
    [InlineData(".environment", false)]
    [InlineData(".envrc.local", false)]
    [InlineData("env", false)]
    [InlineData("file.env.bak", false)]
    [InlineData("notes.env.txt", false)]
    [InlineData("README.md", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void File_name_rules(string name, bool expected)
    {
        Assert.Equal(expected, EnvFiles.IsEnvironmentFileName(name));
    }

    [Theory]
    [InlineData(@"C:\__ql_private_mode_no_such__\.env", true)]
    [InlineData(@"C:\__ql_private_mode_no_such__\.env.local", true)]
    [InlineData(@"C:\__ql_private_mode_no_such__\production.env", true)]
    [InlineData(@"C:\__ql_private_mode_no_such__\.envrc", true)]
    [InlineData(@"C:\__ql_private_mode_no_such__\notes.txt", false)]
    public void Path_uses_the_file_name_only(string path, bool expected)
    {
        Assert.Equal(expected, EnvFiles.IsEnvironmentFile(path));
    }

    [Theory]
    [InlineData("server.pem", "*.pem", true)]
    [InlineData("server.PEM", "*.pem", true)]
    [InlineData(".env", "*.pem", false)]
    [InlineData("id_rsa", "*.pem;id_rsa", true)]
    [InlineData("id_rsa", "*.pem, id_rsa", true)]
    [InlineData("id_rsa", "*.pem\nid_rsa", true)]
    [InlineData("app.env.local", "*.env.*", true)]
    [InlineData("app.env", "*.env.*", false)]
    [InlineData(".environment", ".env*", true)]
    [InlineData(".environment", ".env.*", false)]
    [InlineData("production.env", " .env ; *.env ", true)]
    [InlineData("file.env.bak", "*.env", false)]
    [InlineData("README.md", "*", true)]
    [InlineData("notes.txt", "", false)]
    [InlineData("notes.txt", "   ;  ", false)]
    [InlineData(".env", null, true)]
    [InlineData("notes.txt", null, false)]
    [InlineData("", "*.env", false)]
    [InlineData(null, "*.env", false)]
    public void Custom_patterns_replace_the_built_in_list(string name, string patterns, bool expected)
    {
        Assert.Equal(expected, EnvFiles.IsEnvironmentFileName(name, patterns));
    }

    [Theory]
    [InlineData(@"C:\__ql_private_mode_no_such__\server.pem", "*.pem", true)]
    [InlineData(@"C:\__ql_private_mode_no_such__\.env", "*.pem", false)]
    [InlineData(@"C:\__ql_private_mode_no_such__\notes.txt", "", false)]
    public void Path_uses_only_the_given_patterns(string path, string patterns, bool expected)
    {
        Assert.Equal(expected, EnvFiles.IsEnvironmentFile(path, patterns));
    }

    [Fact]
    public void Existing_directory_is_not_taken()
    {
        var root = Path.Combine(Path.GetTempPath(), "ql-privacymode-" + Guid.NewGuid().ToString("N"));
        var envDirectory = Path.Combine(root, ".env");
        var pemDirectory = Path.Combine(root, "keys.pem");
        var envFile = Path.Combine(root, "app.env");
        var pemFile = Path.Combine(root, "server.pem");
        var textFile = Path.Combine(root, "notes.txt");

        Directory.CreateDirectory(envDirectory);
        Directory.CreateDirectory(pemDirectory);
        File.WriteAllText(envFile, "IGNORED=1");
        File.WriteAllText(pemFile, "IGNORED=1");
        File.WriteAllText(textFile, "hello");

        try
        {
            Assert.False(EnvFiles.IsEnvironmentFile(envDirectory));
            Assert.True(EnvFiles.IsEnvironmentFile(envFile));
            Assert.False(EnvFiles.IsEnvironmentFile(textFile));
            Assert.False(EnvFiles.IsEnvironmentFile(pemDirectory, "*.pem"));
            Assert.True(EnvFiles.IsEnvironmentFile(pemFile, "*.pem"));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
