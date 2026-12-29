using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary><c>GET /Cadence/Discover/Playlists/{id}/Coverage</c>: how much of a Deezer playlist Cadence has.</summary>
    public sealed class PlaylistCoverage
    {
        /// <summary>Gets or sets Deezer's playlist id.</summary>
        public string DeezerId { get; set; } = string.Empty;

        /// <summary>Gets or sets the playlist's track count.</summary>
        public int Total { get; set; }

        /// <summary>Gets or sets how many tracks Cadence has.</summary>
        public int OnCadence { get; set; }

        /// <summary>Gets or sets the artists of the missing tracks — distinct, playlist order, 50 at most.</summary>
        public IReadOnlyList<string> MissingArtists { get; set; } = new List<string>();

        /// <summary>Gets or sets the first 100 tracks in playlist order.</summary>
        public IReadOnlyList<CoverageTrack> Tracks { get; set; } = new List<CoverageTrack>();
    }
}
