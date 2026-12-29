namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>One playlist track and whether Cadence has it (OnCadence or NotOnCadence only).</summary>
    public sealed class CoverageTrack
    {
        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the artist.</summary>
        public string Artist { get; set; } = string.Empty;

        /// <summary>Gets or sets the album title, or null.</summary>
        public string? Album { get; set; }

        /// <summary>Gets or sets whether Cadence has the track.</summary>
        public Availability Availability { get; set; }

        /// <summary>Gets or sets the Jellyfin item id when on Cadence, else null.</summary>
        public string? ItemId { get; set; }
    }
}
