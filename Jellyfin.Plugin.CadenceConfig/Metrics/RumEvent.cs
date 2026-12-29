namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>One client event in a <c>POST /Cadence/Rum</c> batch.</summary>
    public sealed class RumEvent
    {
        /// <summary>Gets or sets the event name; only <see cref="RumEventAllowlist"/> names are counted.</summary>
        public string? Name { get; set; }

        /// <summary>Gets or sets how many times it happened since the last flush (clamped to 1…<see cref="RumIngest.MaxCountPerEvent"/>).</summary>
        public int Count { get; set; } = 1;
    }
}
