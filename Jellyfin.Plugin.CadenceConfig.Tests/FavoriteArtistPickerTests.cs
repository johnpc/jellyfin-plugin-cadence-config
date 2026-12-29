using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class FavoriteArtistPickerTests
    {
        [Fact]
        public void Pick_DistinctTrimmedAlphabetical()
        {
            var picked = FavoriteArtistPicker.Pick(new[] { "Queen", " daft punk ", "Beyoncé", "QUEEN", null, "  ", "Daft Punk" });

            picked.Should().Equal("Beyoncé", "daft punk", "Queen");
        }

        [Fact]
        public void Pick_CapsAt40_SameFortyEveryTime()
        {
            var names = Enumerable.Range(0, 100).Select(i => $"Artist {i:D3}").Reverse().ToList();

            var picked = FavoriteArtistPicker.Pick(names);

            picked.Should().HaveCount(FavoriteArtistPicker.Cap);
            picked[0].Should().Be("Artist 000");
            picked[^1].Should().Be("Artist 039");
        }

        [Fact]
        public void Pick_NothingLiked_IsEmpty()
        {
            FavoriteArtistPicker.Pick(System.Array.Empty<string>()).Should().BeEmpty();
        }
    }
}
