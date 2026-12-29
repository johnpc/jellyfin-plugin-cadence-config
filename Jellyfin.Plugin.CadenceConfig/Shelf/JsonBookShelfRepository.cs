using System.Diagnostics.CodeAnalysis;
using Jellyfin.Plugin.CadenceConfig.Storage;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>The shelf list as one JSON file under Jellyfin's data directory (see <see cref="JsonFileRepository{T}"/>).</summary>
    [ExcludeFromCodeCoverage]
    public sealed class JsonBookShelfRepository : JsonFileRepository<ShelfEntry>, IBookShelfRepository
    {
        /// <summary>Initializes a new instance of the <see cref="JsonBookShelfRepository"/> class.</summary>
        /// <param name="path">The JSON file (its directory is created on first write).</param>
        /// <param name="logger">The logger.</param>
        public JsonBookShelfRepository(string path, ILogger logger)
            : base(path, "book shelf", logger)
        {
        }
    }
}
