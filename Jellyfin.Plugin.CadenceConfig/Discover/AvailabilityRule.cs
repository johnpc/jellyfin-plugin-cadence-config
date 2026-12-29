namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// The one place that turns "does Cadence have it" and "does Lidarr track the artist" into an
    /// <see cref="Availability"/>: on Cadence wins; otherwise a tracked artist means it is being added;
    /// otherwise — including when Lidarr could not be asked — it is simply not on Cadence.
    /// </summary>
    public static class AvailabilityRule
    {
        /// <summary>Resolves the availability.</summary>
        /// <param name="jellyfinItemId">The Jellyfin item when Cadence has it, else null.</param>
        /// <param name="tracking">What Lidarr says about the artist.</param>
        /// <returns>The availability.</returns>
        public static Availability Resolve(string? jellyfinItemId, LidarrTracking tracking)
        {
            if (jellyfinItemId != null)
            {
                return Availability.OnCadence;
            }

            return tracking == LidarrTracking.Tracked ? Availability.BeingAdded : Availability.NotOnCadence;
        }
    }
}
