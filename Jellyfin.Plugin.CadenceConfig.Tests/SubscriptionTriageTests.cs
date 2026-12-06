using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Sync;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class SubscriptionTriageTests
    {
        [Fact]
        public void Classify_SyncsWhenOwnerAndPlaylistExist()
        {
            SubscriptionTriage.Classify(ownerExists: true, playlistExists: true).Should().Be(SubscriptionFate.Sync);
        }

        [Fact]
        public void Classify_PrunesWhenOwnerIsGone_EvenIfPlaylistRemains()
        {
            // A deleted user leaves an orphan playlist shell behind; the subscription itself is what
            // must go, or Jellyfin's playlist lookup null-refs on the missing user every run.
            SubscriptionTriage.Classify(ownerExists: false, playlistExists: true).Should().Be(SubscriptionFate.OwnerGone);
            SubscriptionTriage.Classify(ownerExists: false, playlistExists: false).Should().Be(SubscriptionFate.OwnerGone);
        }

        [Fact]
        public void Classify_SkipsWhenPlaylistWasDeletedByHand()
        {
            SubscriptionTriage.Classify(ownerExists: true, playlistExists: false).Should().Be(SubscriptionFate.PlaylistGone);
        }
    }
}
