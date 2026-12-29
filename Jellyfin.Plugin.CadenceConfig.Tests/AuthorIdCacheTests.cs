using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class AuthorIdCacheTests
    {
        [Fact]
        public void RemembersIdsAndMisses_CaseInsensitively_ForADay()
        {
            var t0 = new DateTimeOffset(2026, 12, 29, 21, 0, 0, TimeSpan.Zero);
            var cache = new AuthorIdCache();

            cache.TryGet("Andy Weir", t0, out _).Should().BeFalse();
            cache.Put("Andy Weir", 42, t0);
            cache.Put(" Nobody ", null, t0);

            cache.TryGet("andy weir", t0.AddHours(23), out var id).Should().BeTrue();
            id.Should().Be(42);
            cache.TryGet("Nobody", t0, out var none).Should().BeTrue("a miss is remembered too");
            none.Should().BeNull();
            cache.TryGet("Andy Weir", t0.AddHours(24), out _).Should().BeFalse("stale after a day");
        }
    }
}
