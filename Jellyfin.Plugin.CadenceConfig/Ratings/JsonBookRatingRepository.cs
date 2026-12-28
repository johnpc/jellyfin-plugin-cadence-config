using System.Diagnostics.CodeAnalysis;
using Jellyfin.Plugin.CadenceConfig.Storage;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Ratings
{
    /// <summary>The rating list as one JSON file under Jellyfin's data directory (see <see cref="JsonFileRepository{T}"/>).</summary>
    [ExcludeFromCodeCoverage]
    public sealed class JsonBookRatingRepository : JsonFileRepository<BookRating>, IBookRatingRepository
    {
        /// <summary>Initializes a new instance of the <see cref="JsonBookRatingRepository"/> class.</summary>
        /// <param name="path">The JSON file (its directory is created on first write).</param>
        /// <param name="logger">The logger.</param>
        public JsonBookRatingRepository(string path, ILogger logger)
            : base(path, "book ratings", logger)
        {
        }
    }
}
