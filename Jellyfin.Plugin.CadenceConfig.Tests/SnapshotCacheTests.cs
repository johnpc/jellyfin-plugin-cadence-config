using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class SnapshotCacheTests
    {
        [Fact]
        public void Get_BuildsOnce_ReusesWithinTtl_RebuildsAfter()
        {
            var clock = DateTimeOffset.Parse("2026-12-29T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
            var builds = 0;
            var cache = new SnapshotCache<string>(() => $"build {++builds}", TimeSpan.FromMinutes(5), () => clock);

            cache.Get().Should().Be("build 1");
            cache.Get().Should().Be("build 1");
            clock = clock.AddMinutes(4).AddSeconds(59);
            cache.Get().Should().Be("build 1");
            clock = clock.AddSeconds(1);
            cache.Get().Should().Be("build 2");
            builds.Should().Be(2);
            cache.Ttl.Should().Be(TimeSpan.FromMinutes(5));
        }
    }
}
