using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class TrackKeyCandidatesTests
    {
        private static DeezerTrack Track(string artist, string title, string? titleShort = null) =>
            new() { Title = title, TitleShort = titleShort, Artist = new DeezerArtist { Name = artist } };

        [Fact]
        public void ArtistVariants_CreditedBandThenFrontPerson()
        {
            TrackKeyCandidates.ArtistVariants("Bob Seger & The Silver Bullet Band")
                .Should().Equal("Bob Seger & The Silver Bullet Band", "Bob Seger");
        }

        [Theory]
        [InlineData("Axwell /\\ Ingrosso", "Axwell")]
        [InlineData("John Travolta & Olivia Newton-John", "John Travolta")]
        [InlineData("Post Malone, Swae Lee", "Post Malone")]
        [InlineData("Shakira feat. Wyclef Jean", "Shakira")]
        [InlineData("Simon and Garfunkel", "Simon")]
        public void ArtistVariants_SplitsOnEveryCreditSeparator(string credit, string primary)
        {
            TrackKeyCandidates.ArtistVariants(credit).Should().Equal(credit, primary);
        }

        [Fact]
        public void ArtistVariants_SingleActHasNoFallback()
        {
            TrackKeyCandidates.ArtistVariants("Radiohead").Should().Equal("Radiohead");
            TrackKeyCandidates.ArtistVariants("  ").Should().BeEmpty();
            TrackKeyCandidates.ArtistVariants(null).Should().BeEmpty();
        }

        [Fact]
        public void ArtistVariants_DoesNotSplitInsideWords()
        {
            // "and" / "x" inside a name are not separators.
            TrackKeyCandidates.ArtistVariants("Alexander Brandon").Should().Equal("Alexander Brandon");
        }

        [Fact]
        public void TitleVariants_PeelsTrailingParentheticalsOneAtATime()
        {
            TrackKeyCandidates.TitleVariants("You're The One That I Want (From “Grease”)", null)
                .Should().Equal("You're The One That I Want (From “Grease”)", "You're The One That I Want");
            TrackKeyCandidates.TitleVariants("Song (From X) [Live]", null)
                .Should().Equal("Song (From X) [Live]", "Song (From X)", "Song");
        }

        [Fact]
        public void TitleVariants_UsesDeezerShortTitleBeforePeeling()
        {
            TrackKeyCandidates.TitleVariants(
                    "Sunflower (Spider-Man: Into the Spider-Verse)", "Sunflower")
                .Should().Equal("Sunflower (Spider-Man: Into the Spider-Verse)", "Sunflower");
        }

        [Fact]
        public void TitleVariants_NeverPeelsToEmptyAndSkipsBlank()
        {
            TrackKeyCandidates.TitleVariants("(Untitled)", null).Should().Equal("(Untitled)");
            TrackKeyCandidates.TitleVariants("  ", "short").Should().BeEmpty();
        }

        [Fact]
        public void ForDeezerTrack_ExactKeyFirstThenLooserCombinations()
        {
            var keys = TrackKeyCandidates.ForDeezerTrack(
                Track("Bob Seger & The Silver Bullet Band", "Old Time Rock & Roll"));

            keys[0].Should().Be(new TrackKey("Bob Seger & The Silver Bullet Band", "Old Time Rock & Roll"));
            keys.Should().Contain(new TrackKey("Bob Seger", "Old Time Rock & Roll"));
            keys.Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void ForDeezerTrack_EmptyWhenNoUsableArtistOrTitle()
        {
            TrackKeyCandidates.ForDeezerTrack(new DeezerTrack { Title = "x" }).Should().BeEmpty();
            TrackKeyCandidates.ForDeezerTrack(Track("A", " ")).Should().BeEmpty();
        }

        [Fact]
        public void ForLibraryItem_IndexesEveryArtistAndAlbumArtistOnce()
        {
            var keys = TrackKeyCandidates.ForLibraryItem(
                new[] { "Axwell", "Ingrosso" },
                new[] { "Axwell /\\ Ingrosso", "axwell" },
                "More Than You Know");

            keys[0].Should().Be(new TrackKey("Axwell", "More Than You Know"));
            keys.Select(k => k.Artist).Distinct().Should().BeEquivalentTo("axwell", "ingrosso", "axwellingrosso");
            keys.Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void ForLibraryItem_FallsBackToAlbumArtistWhenTrackArtistsEmpty()
        {
            var keys = TrackKeyCandidates.ForLibraryItem(
                System.Array.Empty<string>(), new[] { "Bee Gees" }, "More Than A Woman");

            keys.Should().Equal(new TrackKey("Bee Gees", "More Than A Woman"));
        }
    }
}
