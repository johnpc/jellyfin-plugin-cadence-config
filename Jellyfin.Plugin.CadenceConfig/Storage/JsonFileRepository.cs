using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Storage
{
    /// <summary>
    /// A list of records as one JSON file under Jellyfin's data directory (NOT plugin configuration:
    /// these are user data that grow, and the config XML is the admin's settings). Writes go to a temp
    /// file and are renamed into place, so a crash mid-write never leaves a half file. A file that
    /// won't parse is moved aside (never silently overwritten) and the list starts empty. Per-user
    /// stores (ratings, bookmarks) are thin subclasses naming their file.
    /// </summary>
    /// <typeparam name="T">The record type.</typeparam>
    [ExcludeFromCodeCoverage]
    public abstract class JsonFileRepository<T>
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
        private readonly string _path;
        private readonly string _what;
        private readonly ILogger _logger;

        /// <summary>Initializes a new instance of the <see cref="JsonFileRepository{T}"/> class.</summary>
        /// <param name="path">The JSON file (its directory is created on first write).</param>
        /// <param name="what">What the file holds, for the log ("book ratings").</param>
        /// <param name="logger">The logger.</param>
        protected JsonFileRepository(string path, string what, ILogger logger)
        {
            _path = path;
            _what = what;
            _logger = logger;
        }

        /// <summary>Every stored record (empty when nothing has been stored yet, or the file was unreadable).</summary>
        /// <returns>The records.</returns>
        public T[] Load()
        {
            if (!File.Exists(_path))
            {
                return Array.Empty<T>();
            }

            try
            {
                return JsonSerializer.Deserialize<T[]>(File.ReadAllText(_path), Json) ?? Array.Empty<T>();
            }
            catch (JsonException ex)
            {
                var aside = $"{_path}.corrupt-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}";
                File.Move(_path, aside, overwrite: true);
                _logger.LogError(ex, "CadenceConfig: {What} file was unreadable; moved it to {Aside} and started empty.", _what, aside);
                return Array.Empty<T>();
            }
        }

        /// <summary>Replaces every stored record.</summary>
        /// <param name="records">The complete list to persist.</param>
        public void Save(T[] records)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var tmp = $"{_path}.tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(records, Json));
            File.Move(tmp, _path, overwrite: true);
        }
    }
}
