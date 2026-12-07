using System;
using System.Collections.Generic;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Sync
{
    /// <summary>What one subscription's sync produced.</summary>
    /// <param name="Added">Tracks newly added to the Jellyfin playlist.</param>
    /// <param name="FreshMissing">Missing tracks new to the Deezer playlist since the last run (grab candidates).</param>
    public sealed record SyncOutcome(int Added, IReadOnlyList<DeezerTrack> FreshMissing)
    {
        /// <summary>Gets the outcome of a run that could not sync (Deezer unavailable).</summary>
        public static SyncOutcome Nothing { get; } = new(0, Array.Empty<DeezerTrack>());
    }
}
