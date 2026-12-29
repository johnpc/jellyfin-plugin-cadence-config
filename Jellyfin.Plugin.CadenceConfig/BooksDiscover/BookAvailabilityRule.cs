using Jellyfin.Plugin.CadenceConfig.Discover;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// The one place that turns "does Cadence have the audiobook" and "did we just ask BookGrab for it"
    /// into an <see cref="Availability"/>: on Cadence wins; otherwise a grab in the last 24 h means it is
    /// being added; otherwise it is simply not on Cadence.
    /// </summary>
    public static class BookAvailabilityRule
    {
        /// <summary>Resolves the availability.</summary>
        /// <param name="jellyfinItemId">The Jellyfin AudioBook item when Cadence has it, else null.</param>
        /// <param name="recentlyGrabbed">Whether the plugin queued a grab for it in the last 24 h.</param>
        /// <returns>The availability.</returns>
        public static Availability Resolve(string? jellyfinItemId, bool recentlyGrabbed)
        {
            if (jellyfinItemId != null)
            {
                return Availability.OnCadence;
            }

            return recentlyGrabbed ? Availability.BeingAdded : Availability.NotOnCadence;
        }
    }
}
