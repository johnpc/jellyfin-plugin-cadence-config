using System;
using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class ShelfRequestResolutionTests
    {
        private static readonly Guid Alice = Guid.NewGuid();

        private static readonly AudiobookSnapshot Library = new(new[]
        {
            new AudiobookEntry("phm-2", "Part 2", "Project Hail Mary (Unabridged)", "Andy Weir", 2),
            new AudiobookEntry("phm-1", "Part 1", "Project Hail Mary (Unabridged)", "Andy Weir", 1),
            new AudiobookEntry("dune-h", "Dune", null, "Frank Herbert", null),
        });

        private static ShelfRequest R(string title, string? author, int day) =>
            new() { UserId = Alice, Title = title, Author = author, RequestedAt = new DateTimeOffset(2026, 12, day, 0, 0, 0, TimeSpan.Zero) };

        [Fact]
        public void Of_SplitsRequestsByWhetherTheLibraryHasTheBook_KeepingOrder()
        {
            var pending = new[] { R("The Martian", "Andy Weir", 3), R("Project Hail Mary", "Andy Weir", 2), R("Dune", "Frank Herbert", 1) };

            var resolution = ShelfRequestResolution.Of(pending, Library);

            resolution.Added.Select(m => m.ItemId).Should().Equal("phm-1", "dune-h");
            resolution.Added.Select(m => m.Request.Title).Should().Equal("Project Hail Mary", "Dune");
            resolution.AddedItemIds.Should().Equal("phm-1", "dune-h");
            resolution.Pending.Select(r => r.Title).Should().Equal("The Martian");
        }

        [Fact]
        public void Of_ADifferentAuthorsSameTitle_StaysPending()
        {
            var resolution = ShelfRequestResolution.Of(new[] { R("Dune", "Someone Else", 1) }, Library);

            resolution.Added.Should().BeEmpty();
            resolution.Pending.Should().ContainSingle();
        }

        [Fact]
        public void Of_WithAnEmptyLibraryOrNoRequests_IsAllPendingOrEmpty()
        {
            ShelfRequestResolution.Of(new[] { R("Dune", null, 1) }, AudiobookSnapshot.Empty).Pending.Should().ContainSingle();
            var none = ShelfRequestResolution.Of(null, Library);
            none.Added.Should().BeEmpty();
            none.Pending.Should().BeEmpty();
        }
    }
}
