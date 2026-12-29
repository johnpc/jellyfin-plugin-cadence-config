namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>Whether a RUM batch is taken.</summary>
    public enum RumBatchVerdict
    {
        /// <summary>Within limits: count what is allowlisted, drop the rest silently.</summary>
        Accepted,

        /// <summary>More than <see cref="RumIngest.MaxEvents"/> events: refused whole (400).</summary>
        TooLarge,
    }
}
