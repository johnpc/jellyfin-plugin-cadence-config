using System;
using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Community;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookGroupingTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private static readonly Guid Part1 = Guid.NewGuid();
        private static readonly Guid Part2 = Guid.NewGuid();
        private static readonly Guid Part3 = Guid.NewGuid();
        private static readonly Guid Loose = Guid.NewGuid();

        private static ReaderStateRow Row(Guid user, Guid item, string? album, string name, int? index, string? author = "Terry Pratchett") =>
            new(user, "u", item, album, name, index, author, false, 0, null);

        [Fact]
        public void Books_GroupsPartsByNormalizedAlbum_IdIsTheFirstPart_PartsInPlayOrder()
        {
            var rows = new[]
            {
                Row(Alice, Part3, "Hogfather (Unabridged)", "03 Three", 3),
                Row(Alice, Part1, "Hogfather", "01 One", 1),
                Row(Alice, Part2, "HOGFATHER", "02 Two", 2),
            };

            var books = BookGrouping.Books(rows);

            var book = books.Should().ContainSingle().Subject;
            book.ItemId.Should().Be(Part1);
            book.Title.Should().Be("Hogfather");
            book.Author.Should().Be("Terry Pratchett");
            book.PartIds.Should().Equal(Part1, Part2, Part3);
        }

        [Fact]
        public void Books_CountsEachPartOnce_AcrossUsers()
        {
            var rows = new[]
            {
                Row(Alice, Part1, "Dune", "Part 1", 1),
                Row(Bob, Part1, "Dune", "Part 1", 1),
                Row(Alice, Part2, "Dune", "Part 2", 2),
                Row(Bob, Part2, "Dune", "Part 2", 2),
            };

            var book = BookGrouping.Books(rows).Should().ContainSingle().Subject;

            book.PartIds.Should().Equal(Part1, Part2);
        }

        [Fact]
        public void Books_ALooseFileIsItsOwnBook_TitledByName_EvenWhenAnotherLooseFileExists()
        {
            var other = Guid.NewGuid();
            var rows = new[]
            {
                Row(Alice, Loose, null, "Project Hail Mary", null, "Andy Weir"),
                Row(Alice, other, "  ", "The Martian", null, "Andy Weir"),
                Row(Alice, Part1, "Dune", "Part 1", 1, "Frank Herbert"),
            };

            var books = BookGrouping.Books(rows);

            books.Should().HaveCount(3);
            books.Select(b => b.Title).Should().BeEquivalentTo("Project Hail Mary", "The Martian", "Dune");
            books.Single(b => b.ItemId == Loose).PartIds.Should().Equal(Loose);
            books.Single(b => b.ItemId == other).Author.Should().Be("Andy Weir");
        }

        [Fact]
        public void Books_OrdersPartsByIndexThenName_NullIndexFirst()
        {
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            var rows = new[]
            {
                Row(Alice, Part2, "Emma", "B", null),
                Row(Alice, Part1, "Emma", "A", null),
                Row(Alice, a, "Emma", "Z", 1),
                Row(Alice, b, "Emma", "Y", 2),
            };

            var book = BookGrouping.Books(rows).Should().ContainSingle().Subject;

            book.ItemId.Should().Be(Part1, "no index sorts as 0, then names ordinally");
            book.PartIds.Should().Equal(Part1, Part2, a, b);
        }

        [Fact]
        public void ByPart_MapsEveryPartToItsBook()
        {
            var rows = new[]
            {
                Row(Alice, Part1, "Dune", "Part 1", 1),
                Row(Alice, Part2, "Dune", "Part 2", 2),
                Row(Alice, Loose, null, "Solo", null),
            };
            var books = BookGrouping.Books(rows);

            var byPart = BookGrouping.ByPart(books);

            byPart.Should().HaveCount(3);
            byPart[Part2].ItemId.Should().Be(Part1);
            byPart[Loose].ItemId.Should().Be(Loose);
            BookGrouping.Books(Array.Empty<ReaderStateRow>()).Should().BeEmpty();
        }
    }
}
