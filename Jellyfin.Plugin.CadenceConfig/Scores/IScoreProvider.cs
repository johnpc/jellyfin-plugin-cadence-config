using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>A community-rating catalogue that can be searched by title and author.</summary>
    public interface IScoreProvider
    {
        /// <summary>Gets which catalogue this is.</summary>
        ScoreSource Source { get; }

        /// <summary>Gets a value indicating whether the provider can be used right now (e.g. its token is set).</summary>
        bool IsConfigured { get; }

        /// <summary>Searches the catalogue. Throws <see cref="ScoreProviderException"/> on a failed request.</summary>
        /// <param name="title">The library title.</param>
        /// <param name="author">The library author, or empty.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The hits, best first as the provider ranks them.</returns>
        Task<IReadOnlyList<ScoreCandidate>> SearchAsync(string title, string author, CancellationToken cancellationToken);
    }
}
