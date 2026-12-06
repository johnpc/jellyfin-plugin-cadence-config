using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Sync;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class NewTracksTests
    {
        private static DeezerTrack T(long id) => new() { Id = id, Title = $"t{id}" };

        [Fact]
        public void Since_ReturnsOnlyUnseenTracks_InOrder()
        {
            var fresh = NewTracks.Since(new long[] { 1, 2 }, new[] { T(2), T(3), T(1), T(4) });

            fresh.Should().HaveCount(2);
            fresh[0].Id.Should().Be(3);
            fresh[1].Id.Should().Be(4);
        }

        [Fact]
        public void Since_TreatsAnIdlessTrackAsNew()
        {
            NewTracks.Since(new long[] { 1 }, new[] { T(0), T(1) }).Should().ContainSingle(t => t.Id == 0);
        }

        [Fact]
        public void Since_WithNothingKnown_IsEverything()
        {
            // First run after upgrade: every missing track is "new" once, then the known set is saved.
            NewTracks.Since(System.Array.Empty<long>(), new[] { T(5), T(6) }).Should().HaveCount(2);
        }

        [Fact]
        public void Ids_SkipsZeroAndDuplicates()
        {
            NewTracks.Ids(new[] { T(0), T(7), T(7), T(8) }).Should().Equal(7, 8);
        }
    }
}
