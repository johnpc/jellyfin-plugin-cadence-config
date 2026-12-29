using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class AudiobookSnapshotTests
    {
        private static readonly AudiobookSnapshot Library = new(new[]
        {
            new AudiobookEntry("phm-2", "Part 2", "Project Hail Mary (Unabridged)", "Andy Weir", 2),
            new AudiobookEntry("phm-1", "Part 1", "Project Hail Mary (Unabridged)", "Andy Weir", 1),
            new AudiobookEntry("dune-h", "Dune", null, "Frank Herbert", null),
            new AudiobookEntry("dune-x", "Dune: A Graphic Adaptation", null, "Someone Else", null),
            new AudiobookEntry("ft", "The Fourth Turning Is Here", "The Fourth Turning Is Here: What the Seasons of History Tell Us", "Neil Howe", null),
            new AudiobookEntry("anon", "Meditations", null, null, null),
            new AudiobookEntry("roles", "Capital", null, "Karl Marx, Paul North - editor, Paul Reitter - translator", null),
        });

        [Fact]
        public void Find_ByAlbumOrName_NormalizedTitle_FirstPartWins()
        {
            Library.Find("Project Hail Mary", "Andy Weir").Should().Be("phm-1", "parts are ordered so the hit is part 1");
            Library.Find("project hail mary", null).Should().Be("phm-1", "an unknown author matches on title alone");
            Library.Find("The Fourth Turning Is Here", "Neil Howe").Should().Be("ft", "the item name matches when the album carries a subtitle");
            Library.Find("Capital", "Marx").Should().Be("roles");
        }

        [Fact]
        public void Find_AuthorsMustAgree_WhenBothAreKnown()
        {
            Library.Find("Dune", "Frank Herbert").Should().Be("dune-h");
            Library.Find("Dune", "Herbert, Frank").Should().Be("dune-h");
            Library.Find("Dune", "Brian Herbert").Should().Be("dune-h", "a shared surname token is enough");
            Library.Find("Dune", "Denis Villeneuve").Should().BeNull("a different author's Dune is not this Dune");
            Library.Find("Meditations", "Marcus Aurelius").Should().Be("anon", "a library item with no author still matches");
        }

        [Fact]
        public void Find_ToleratesASubtitleOnEitherSide_PreferringTheLongestSharedTitle()
        {
            Library.Find("The Fourth Turning Is Here: What the Seasons of History Tell Us About How and When This Crisis Will End", "Neil Howe").Should().Be("ft");
            Library.Find("Dune: Deluxe Edition", "Frank Herbert").Should().Be("dune-h");
            Library.Find("Dun", "Frank Herbert").Should().BeNull("too short to be a prefix match");
            Library.Find("Project", "Andy Weir").Should().Be("phm-1", "the tolerance is symmetric, as in BookMatcher: a 4+ character whole-word prefix on either side");
        }

        [Fact]
        public void Find_Nothing_ForBlankTitlesOrAnEmptyLibrary()
        {
            Library.Find(" ", "x").Should().BeNull();
            Library.Find(null, null).Should().BeNull();
            AudiobookSnapshot.Empty.Find("Dune", "Frank Herbert").Should().BeNull();
            AudiobookSnapshot.Empty.Count.Should().Be(0);
            Library.Count.Should().Be(7);
        }

        [Fact]
        public void AuthorNames_AreDistinct_RolesStripped_InPartOrder()
        {
            Library.AuthorNames.Should().Equal("Karl Marx", "Frank Herbert", "Someone Else", "Neil Howe", "Andy Weir");
        }
    }
}
