using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class DeezerMatcherTests
    {
        private static DeezerTrack Track(string artist, string title) =>
            new() { Title = title, Artist = new DeezerArtist { Name = artist } };

        [Fact]
        public void Match_FoundTracksReturnLibraryIds_MissingReturnArtists()
        {
            var library = new Dictionary<TrackKey, string>
            {
                [new TrackKey("The Beatles", "Hey Jude")] = "jf-heyjude",
                [new TrackKey("Radiohead", "Creep")] = "jf-creep",
            };
            var deezer = new[]
            {
                Track("The Beatles", "Hey Jude (Remastered 2015)"), // matches (catalog noise)
                Track("Radiohead", "Creep"), // matches
                Track("Boygenius", "Not Strong Enough"), // missing → artist
            };

            var result = DeezerMatcher.Match(deezer, library);

            result.FoundItemIds.Should().Equal("jf-heyjude", "jf-creep");
            result.MissingArtists.Should().Equal("Boygenius");
            result.FoundCount.Should().Be(2);
            result.MissingArtistCount.Should().Be(1);
        }

        [Fact]
        public void Match_FallsBackToPrimaryArtistAndPeeledTitle()
        {
            // Library files Seger under the front person; Deezer credits the band. Deezer tags the
            // Grease duet with a soundtrack parenthetical the library's title does not carry.
            var library = new Dictionary<TrackKey, string>
            {
                [new TrackKey("Bob Seger", "Old Time Rock & Roll")] = "jf-seger",
                [new TrackKey("John Travolta", "You're the One That I Want")] = "jf-grease",
                [new TrackKey("Post Malone", "Sunflower")] = "jf-sunflower",
            };
            var deezer = new[]
            {
                Track("Bob Seger & The Silver Bullet Band", "Old Time Rock & Roll"),
                Track("John Travolta", "You're The One That I Want (From “Grease”)"),
                new DeezerTrack
                {
                    Title = "Sunflower (Spider-Man: Into the Spider-Verse)",
                    TitleShort = "Sunflower",
                    Artist = new DeezerArtist { Name = "Post Malone" },
                },
            };

            var result = DeezerMatcher.Match(deezer, library);

            result.FoundItemIds.Should().Equal("jf-seger", "jf-grease", "jf-sunflower");
            result.MissingArtists.Should().BeEmpty();
        }

        [Fact]
        public void Match_PrefersExactKeyOverFallback()
        {
            // Both a band-credited and a solo-credited copy exist; the exact credit must win.
            var library = new Dictionary<TrackKey, string>
            {
                [new TrackKey("Bob Seger", "Old Time Rock & Roll")] = "jf-solo",
                [new TrackKey("Bob Seger & The Silver Bullet Band", "Old Time Rock & Roll")] = "jf-band",
            };

            var result = DeezerMatcher.Match(
                new[] { Track("Bob Seger & The Silver Bullet Band", "Old Time Rock & Roll") }, library);

            result.FoundItemIds.Should().Equal("jf-band");
        }

        [Fact]
        public void Match_FallbackDoesNotInventMatchesForDifferentSongs()
        {
            var library = new Dictionary<TrackKey, string>
            {
                [new TrackKey("Bob Seger", "Night Moves")] = "jf-nightmoves",
            };

            var result = DeezerMatcher.Match(
                new[] { Track("Bob Seger & The Silver Bullet Band", "Old Time Rock & Roll") }, library);

            result.FoundItemIds.Should().BeEmpty();
            result.MissingArtists.Should().Equal("Bob Seger & The Silver Bullet Band");
        }

        [Fact]
        public void Match_DedupsFoundIdsAndMissingArtists()
        {
            var library = new Dictionary<TrackKey, string>
            {
                [new TrackKey("Daft Punk", "One More Time")] = "jf-omt",
            };
            var deezer = new[]
            {
                Track("Daft Punk", "One More Time"),
                Track("Daft Punk", "One More Time (Radio Edit)"), // same normalized → same id
                Track("Phoebe Bridgers", "Motion Sickness"),
                Track("phoebe bridgers", "Kyoto"), // second miss, SAME artist → dedup'd
            };

            var result = DeezerMatcher.Match(deezer, library);

            result.FoundItemIds.Should().Equal("jf-omt"); // deduped
            result.MissingArtists.Should().Equal("Phoebe Bridgers"); // deduped by normalized name
            // MissingTracks keeps EVERY missing track (not deduped by artist) for per-track grabbing.
            result.MissingTracks.Should().HaveCount(2);
            result.MissingTracks.Select(t => t.Title).Should().Equal("Motion Sickness", "Kyoto");
        }

        [Fact]
        public void Match_SkipsTracksWithNoArtistOrTitle()
        {
            var deezer = new[]
            {
                new DeezerTrack { Title = "No Artist", Artist = null },
                new DeezerTrack { Title = null, Artist = new DeezerArtist { Name = "No Title" } },
            };

            var result = DeezerMatcher.Match(deezer, new Dictionary<TrackKey, string>());

            result.FoundItemIds.Should().BeEmpty();
            result.MissingArtists.Should().BeEmpty();
        }

        [Fact]
        public void Resolve_FindsOneTrack_ExactKeyFirst_NullWhenMissingOrUnusable()
        {
            var library = new Dictionary<TrackKey, string>
            {
                [new TrackKey("Daft Punk", "Aerodynamic")] = "id-aero",
            };

            DeezerMatcher.Resolve(new DeezerTrack { Title = "Aerodynamic (Remastered)", Artist = new DeezerArtist { Name = "Daft Punk" } }, library).Should().Be("id-aero");
            DeezerMatcher.Resolve(new DeezerTrack { Title = "Halo", Artist = new DeezerArtist { Name = "Beyoncé" } }, library).Should().BeNull();
            DeezerMatcher.Resolve(new DeezerTrack { Title = null, Artist = null }, library).Should().BeNull();
        }
    }
}
