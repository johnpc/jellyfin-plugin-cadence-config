namespace Jellyfin.Plugin.CadenceConfig.Sync
{
    /// <summary>What the sync task should do with one saved Deezer subscription this run.</summary>
    public enum SubscriptionFate
    {
        /// <summary>Owner and playlist both exist: sync it.</summary>
        Sync,

        /// <summary>The Jellyfin user who subscribed is gone: the subscription is dead weight — prune it.</summary>
        OwnerGone,

        /// <summary>The mirrored Jellyfin playlist is gone (deleted by hand): skip it, keep the subscription.</summary>
        PlaylistGone,
    }

    /// <summary>
    /// Decides a subscription's fate before any Jellyfin call that could throw. Jellyfin's
    /// <c>GetPlaylistForUser</c> null-refs on a deleted owner, and one such subscription used to
    /// abort the whole sync run — every other user's playlists stopped refreshing (Nov 2026).
    /// Pure, so the rule is unit-tested; the task supplies the two existence facts.
    /// </summary>
    public static class SubscriptionTriage
    {
        /// <summary>Classifies a subscription from whether its owner and playlist still exist.</summary>
        /// <param name="ownerExists">Whether the subscribing Jellyfin user still exists.</param>
        /// <param name="playlistExists">Whether the mirrored Jellyfin playlist still exists.</param>
        /// <returns>The fate.</returns>
        public static SubscriptionFate Classify(bool ownerExists, bool playlistExists)
        {
            if (!ownerExists)
            {
                return SubscriptionFate.OwnerGone;
            }

            return playlistExists ? SubscriptionFate.Sync : SubscriptionFate.PlaylistGone;
        }
    }
}
