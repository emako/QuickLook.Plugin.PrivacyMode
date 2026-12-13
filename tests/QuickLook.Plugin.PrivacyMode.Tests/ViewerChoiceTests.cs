using System;
using Xunit;

namespace QuickLook.Plugin.PrivacyMode.Tests;

public class ViewerChoiceTests
{
    [Fact]
    public void Highest_priority_match_wins_and_this_plugin_is_not_asked()
    {
        var self = typeof(ViewerChoice).Assembly.GetName().Name;
        var chosen = ViewerChoice.Choose(@"C:\secrets\.env", new[]
        {
            new ViewerChoice.Candidate("QuickLook.Plugin.ImageViewer", 0, _ => false),
            new ViewerChoice.Candidate(self, 1, _ => throw new InvalidOperationException("asked")),
            new ViewerChoice.Candidate("QuickLook.Plugin.HtmlViewer", 0, _ => false),
            new ViewerChoice.Candidate("QuickLook.Plugin.TextViewer", -5, _ => true),
            new ViewerChoice.Candidate("QuickLook.Plugin.OfficeViewer", 2, _ => true),
        });

        Assert.Equal("QuickLook.Plugin.OfficeViewer", chosen);
    }

    [Fact]
    public void A_throwing_viewer_is_skipped()
    {
        var chosen = ViewerChoice.Choose(@"C:\secrets\.env", new[]
        {
            new ViewerChoice.Candidate("QuickLook.Plugin.Broken", 10, _ => throw new InvalidOperationException()),
            new ViewerChoice.Candidate("QuickLook.Plugin.TextViewer", -5, _ => true),
        });

        Assert.Equal("QuickLook.Plugin.TextViewer", chosen);
    }

    [Fact]
    public void Equal_priority_keeps_the_given_order()
    {
        var chosen = ViewerChoice.Choose(@"C:\secrets\.env", new[]
        {
            new ViewerChoice.Candidate("First", 0, _ => true),
            new ViewerChoice.Candidate("Second", 0, _ => true),
        });

        Assert.Equal("First", chosen);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Empty_path_matches_nothing(string path)
    {
        var chosen = ViewerChoice.Choose(path, new[]
        {
            new ViewerChoice.Candidate("QuickLook.Plugin.TextViewer", -5, _ => true),
        });

        Assert.Null(chosen);
    }

    [Fact]
    public void Nobody_else_accepting_matches_nothing()
    {
        var self = typeof(ViewerChoice).Assembly.GetName().Name;
        var chosen = ViewerChoice.Choose(@"C:\secrets\.env", new[]
        {
            new ViewerChoice.Candidate(self, 1, _ => true),
            new ViewerChoice.Candidate("QuickLook.Plugin.ImageViewer", 0, _ => false),
            new ViewerChoice.Candidate("", 5, _ => true),
            new ViewerChoice.Candidate("QuickLook.Plugin.NoHandler", 4, null),
        });

        Assert.Null(chosen);
    }
}
