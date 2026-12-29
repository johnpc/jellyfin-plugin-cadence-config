using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookReleaseWindowTests
    {
        [Theory]
        [InlineData(2026, true)]
        [InlineData(2025, true)]
        [InlineData(2024, false)]
        [InlineData(2027, false)]
        [InlineData(2030, false)]
        [InlineData(null, false)]
        public void IsRecent_ThisYearOrLast_NeverTheFuture(int? year, bool expected)
        {
            BookReleaseWindow.IsRecent(year, 2026).Should().Be(expected);
        }

        [Fact]
        public void Recent_FiltersAndDedupesByKey()
        {
            var works = new[]
            {
                new CatalogBook { Key = "ol:1", Title = "Ghostbloods 3", Year = 2030 },
                new CatalogBook { Key = "ol:2", Title = "New", Year = 2026 },
                new CatalogBook { Key = "ol:2", Title = "New again", Year = 2026 },
                new CatalogBook { Key = "ol:3", Title = "Last year", Year = 2025 },
                new CatalogBook { Key = "ol:4", Title = "Undated" },
            };

            BookReleaseWindow.Recent(works, 2026).Select(w => w.Key).Should().Equal("ol:2", "ol:3");
        }

        [Fact]
        public void Authors_DistinctAlphabeticalCapped()
        {
            var names = Enumerable.Range(0, 50).Select(i => $"Author {i:00}").Concat(new[] { "author 00", " ", null, "Aardvark" });

            var picked = BookReleaseWindow.Authors(names);

            picked.Should().HaveCount(BookReleaseWindow.AuthorCap);
            picked[0].Should().Be("Aardvark");
            picked[1].Should().Be("Author 00");
            picked.Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void NewestFirst_ByYearThenTitle_UndatedLast()
        {
            var books = new[]
            {
                new DiscoverBook { Title = "B 2025", Year = 2025 },
                new DiscoverBook { Title = "undated" },
                new DiscoverBook { Title = "b 2026", Year = 2026 },
                new DiscoverBook { Title = "A 2026", Year = 2026 },
            };

            BookReleaseWindow.NewestFirst(books).Select(b => b.Title).Should().Equal("A 2026", "b 2026", "B 2025", "undated");
        }
    }
}
