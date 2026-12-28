using System.Diagnostics.CodeAnalysis;
using Jellyfin.Plugin.CadenceConfig.Storage;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Bookmarks
{
    /// <summary>The bookmark list as one JSON file under Jellyfin's data directory (see <see cref="JsonFileRepository{T}"/>).</summary>
    [ExcludeFromCodeCoverage]
    public sealed class JsonBookBookmarkRepository : JsonFileRepository<BookBookmark>, IBookBookmarkRepository
    {
        /// <summary>Initializes a new instance of the <see cref="JsonBookBookmarkRepository"/> class.</summary>
        /// <param name="path">The JSON file (its directory is created on first write).</param>
        /// <param name="logger">The logger.</param>
        public JsonBookBookmarkRepository(string path, ILogger logger)
            : base(path, "book bookmarks", logger)
        {
        }
    }
}
