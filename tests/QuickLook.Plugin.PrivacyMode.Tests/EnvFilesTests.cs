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

    [Fact]
    public void Existing_directory_is_not_taken()
    {
        var root = Path.Combine(Path.GetTempPath(), "ql-privacymode-" + Guid.NewGuid().ToString("N"));
        var envDirectory = Path.Combine(root, ".env");
        var envFile = Path.Combine(root, "app.env");
        var textFile = Path.Combine(root, "notes.txt");

        Directory.CreateDirectory(envDirectory);
        File.WriteAllText(envFile, "IGNORED=1");
        File.WriteAllText(textFile, "hello");

        try
        {
            Assert.False(EnvFiles.IsEnvironmentFile(envDirectory));
            Assert.True(EnvFiles.IsEnvironmentFile(envFile));
            Assert.False(EnvFiles.IsEnvironmentFile(textFile));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
