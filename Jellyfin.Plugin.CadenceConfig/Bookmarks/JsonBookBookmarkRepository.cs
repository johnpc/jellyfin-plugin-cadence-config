using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Bookmarks
{
    /// <summary>
    /// The bookmark list as one JSON file under Jellyfin's data directory (NOT plugin configuration:
    /// bookmarks are user data that grows, and the config XML is the admin's settings). Writes go to a
    /// temp file and are renamed into place, so a crash mid-write never leaves a half file. A file
    /// that won't parse is moved aside (never silently overwritten) and the list starts empty.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class JsonBookBookmarkRepository : IBookBookmarkRepository
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
        private readonly string _path;
        private readonly ILogger _logger;

        /// <summary>Initializes a new instance of the <see cref="JsonBookBookmarkRepository"/> class.</summary>
        /// <param name="path">The JSON file (its directory is created on first write).</param>
        /// <param name="logger">The logger.</param>
        public JsonBookBookmarkRepository(string path, ILogger logger)
        {
            _path = path;
            _logger = logger;
        }

        /// <inheritdoc />
        public BookBookmark[] Load()
        {
            if (!File.Exists(_path))
            {
                return Array.Empty<BookBookmark>();
            }

            try
            {
                return JsonSerializer.Deserialize<BookBookmark[]>(File.ReadAllText(_path), Json) ?? Array.Empty<BookBookmark>();
            }
            catch (JsonException ex)
            {
                var aside = $"{_path}.corrupt-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}";
                File.Move(_path, aside, overwrite: true);
                _logger.LogError(ex, "CadenceConfig: book bookmarks file was unreadable; moved it to {Aside} and started empty.", aside);
                return Array.Empty<BookBookmark>();
            }
        }

        /// <inheritdoc />
        public void Save(BookBookmark[] bookmarks)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var tmp = $"{_path}.tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(bookmarks, Json));
            File.Move(tmp, _path, overwrite: true);
        }
    }
}
