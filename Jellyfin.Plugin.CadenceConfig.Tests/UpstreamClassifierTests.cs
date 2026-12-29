using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Configuration;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class UpstreamClassifierTests
    {
        private static readonly PluginConfiguration Config = new()
        {
            LidarrUrl = "http://10.0.0.14:8686/",
            BookGrabUrl = "http://10.0.0.14:3333",
            StorytellerUrl = "https://storyteller.example.org",
            MusicGrabberUrl = " https://musicgrabber.example.org/ ",
        };

        [Theory]
        [InlineData("http://10.0.0.14:8686/api/v1/artist", UpstreamDependency.Lidarr)]
        [InlineData("http://10.0.0.14:3333/api/grab", UpstreamDependency.BookGrab)]
        [InlineData("https://storyteller.example.org/api/v2/books", UpstreamDependency.Storyteller)]
        [InlineData("https://STORYTELLER.example.org:443/api/v2/token", UpstreamDependency.Storyteller)]
        [InlineData("https://musicgrabber.example.org/api/bulk-import-async", UpstreamDependency.MusicGrabber)]
        [InlineData("https://api.deezer.com/playlist/1", UpstreamDependency.Deezer)]
        [InlineData("https://deezer.com/", UpstreamDependency.Deezer)]
        [InlineData("https://api.hardcover.app/v1/graphql", UpstreamDependency.Hardcover)]
        [InlineData("https://openlibrary.org/search.json?q=x", UpstreamDependency.OpenLibrary)]
        [InlineData("https://covers.openlibrary.org/b/id/1-L.jpg", UpstreamDependency.OpenLibrary)]
        [InlineData("https://api.music.apple.com/v1/catalog/us/playlists/pl.x", UpstreamDependency.AppleMusic)]
        [InlineData("https://example.com/", UpstreamDependency.Other)]
        [InlineData("https://notdeezer.com/", UpstreamDependency.Other)]
        [InlineData("http://10.0.0.14:9999/", UpstreamDependency.Other)]
        public void Classify_ByConfiguredAuthority_ThenWellKnownDomain(string url, UpstreamDependency expected)
        {
            UpstreamClassifier.Classify(new Uri(url), Config).Should().Be(expected);
        }

        [Fact]
        public void Classify_IsOther_ForNoUrl_ARelativeUrl_OrNothingConfigured()
        {
            UpstreamClassifier.Classify(null, Config).Should().Be(UpstreamDependency.Other);
            UpstreamClassifier.Classify(new Uri("/relative", UriKind.Relative), Config).Should().Be(UpstreamDependency.Other);
            UpstreamClassifier.Classify(new Uri("http://10.0.0.14:8686/api/v1/artist"), new PluginConfiguration()).Should().Be(UpstreamDependency.Other);
            UpstreamClassifier.Classify(new Uri("http://lidarr/"), new PluginConfiguration { LidarrUrl = "not a url" }).Should().Be(UpstreamDependency.Other);
        }

        [Fact]
        public void Label_IsTheContractSpelling()
        {
            UpstreamClassifier.Label(UpstreamDependency.Lidarr).Should().Be("lidarr");
            UpstreamClassifier.Label(UpstreamDependency.BookGrab).Should().Be("bookgrab");
            UpstreamClassifier.Label(UpstreamDependency.OpenLibrary).Should().Be("openlibrary");
            UpstreamClassifier.Label(UpstreamDependency.AppleMusic).Should().Be("applemusic");
            UpstreamClassifier.Label(UpstreamDependency.MusicGrabber).Should().Be("musicgrabber");
            UpstreamClassifier.Label(UpstreamDependency.Other).Should().Be("other");
        }
    }
}
