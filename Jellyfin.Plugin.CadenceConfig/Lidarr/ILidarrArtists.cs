using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.Lidarr
{
    /// <summary>The artists Lidarr is tracking — what tells "not on Cadence yet" from "being added".</summary>
    public interface ILidarrArtists
    {
        /// <summary>
        /// The names of every artist Lidarr tracks, or null when Lidarr is not configured or did not
        /// answer — in which case nothing can be reported as being added.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The tracked artist names, or null.</returns>
        Task<IReadOnlyList<string>?> TrackedArtistNamesAsync(CancellationToken cancellationToken);
    }
}
