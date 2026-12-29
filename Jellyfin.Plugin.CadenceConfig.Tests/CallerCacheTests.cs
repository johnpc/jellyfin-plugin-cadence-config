using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class CallerCacheTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();

        [Fact]
        public void Fresh_PerCaller_ForTheTtl()
        {
            var clock = DateTimeOffset.UnixEpoch;
            var cache = new CallerCache<string>(TimeSpan.FromHours(6), () => clock);

            cache.Fresh(Alice).Should().BeNull();
            cache.Put(Alice, "alice's");
            cache.Fresh(Alice).Should().Be("alice's");
            cache.Fresh(Bob).Should().BeNull();

            clock = clock.AddHours(5).AddMinutes(59);
            cache.Fresh(Alice).Should().Be("alice's");
            clock = clock.AddMinutes(1);
            cache.Fresh(Alice).Should().BeNull();

            cache.Put(Alice, "again");
            cache.Fresh(Alice).Should().Be("again");
            cache.Ttl.Should().Be(TimeSpan.FromHours(6));
        }
    }
}
