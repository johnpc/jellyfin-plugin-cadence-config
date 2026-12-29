using System.Diagnostics.CodeAnalysis;
using Jellyfin.Plugin.CadenceConfig.Storage;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>The pending shelf requests as one JSON file under Jellyfin's data directory (see <see cref="JsonFileRepository{T}"/>).</summary>
    [ExcludeFromCodeCoverage]
    public sealed class JsonShelfRequestRepository : JsonFileRepository<ShelfRequest>, IShelfRequestRepository
    {
        /// <summary>Initializes a new instance of the <see cref="JsonShelfRequestRepository"/> class.</summary>
        /// <param name="path">The JSON file (its directory is created on first write).</param>
        /// <param name="logger">The logger.</param>
        public JsonShelfRequestRepository(string path, ILogger logger)
            : base(path, "shelf requests", logger)
        {
        }
    }
}
