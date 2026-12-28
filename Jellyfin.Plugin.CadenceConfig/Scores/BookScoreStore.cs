using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// The on-disk record of every book's verdict: one JSON file under the plugin's data directory
    /// (never plugin configuration — scores are cached catalogue data, not settings, and there are
    /// hundreds of them). Reads are served from memory; every mutation rewrites the file under a lock.
    /// </summary>
    public sealed class BookScoreStore
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }, // "matched", not 0 — the file outlives enum reorderings
        };

        private readonly string _path;
        private readonly object _gate = new();
        private Dictionary<string, BookScore>? _books;
        private DateTimeOffset? _lastRun;

        /// <summary>Initializes a new instance of the <see cref="BookScoreStore"/> class.</summary>
        /// <param name="path">The JSON file (its directory is created on first save).</param>
        public BookScoreStore(string path)
        {
            _path = path;
        }

        /// <summary>Gets when the last refresh run finished, or null when none has.</summary>
        public DateTimeOffset? LastRun
        {
            get
            {
                Load();
                return _lastRun;
            }
        }

        /// <summary>The stored verdict for a book, or null.</summary>
        /// <param name="bookKey">The anchor item id.</param>
        /// <returns>The verdict.</returns>
        public BookScore? Get(string bookKey)
        {
            Load();
            lock (_gate)
            {
                return _books!.TryGetValue(bookKey, out var score) ? score : null;
            }
        }

        /// <summary>Every stored verdict.</summary>
        /// <returns>A snapshot.</returns>
        public IReadOnlyList<BookScore> All()
        {
            Load();
            lock (_gate)
            {
                return _books!.Values.ToList();
            }
        }

        /// <summary>Records a verdict (replacing any earlier one for the book) and writes the file.</summary>
        /// <param name="score">The verdict.</param>
        public void Upsert(BookScore score)
        {
            Load();
            lock (_gate)
            {
                _books![score.BookKey] = score;
                Write();
            }
        }

        /// <summary>Drops books no longer in the library and stamps the run; writes the file.</summary>
        /// <param name="liveKeys">The anchor ids of every book the library has now.</param>
        /// <param name="finishedAt">When the run finished.</param>
        public void CompleteRun(IEnumerable<string> liveKeys, DateTimeOffset finishedAt)
        {
            Load();
            lock (_gate)
            {
                var keep = new HashSet<string>(liveKeys, StringComparer.OrdinalIgnoreCase);
                foreach (var gone in _books!.Keys.Where(k => !keep.Contains(k)).ToList())
                {
                    _books.Remove(gone);
                }

                _lastRun = finishedAt;
                Write();
            }
        }

        private void Load()
        {
            lock (_gate)
            {
                if (_books != null)
                {
                    return;
                }

                _books = new Dictionary<string, BookScore>(StringComparer.OrdinalIgnoreCase);
                if (!File.Exists(_path))
                {
                    return;
                }

                try
                {
                    var file = JsonSerializer.Deserialize<StoreFile>(File.ReadAllText(_path), Json);
                    _lastRun = file?.LastRun;
                    foreach (var score in file?.Books ?? new List<BookScore>())
                    {
                        _books[score.BookKey] = score;
                    }
                }
                catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
                {
                    // A corrupt or unreadable file is treated as empty; the next run rebuilds it.
                    _books.Clear();
                    _lastRun = null;
                }
            }
        }

        private void Write()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var file = new StoreFile { LastRun = _lastRun, Books = _books!.Values.OrderBy(b => b.Title, StringComparer.Ordinal).ToList() };
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(file, Json));
            File.Move(tmp, _path, overwrite: true);
        }

        private sealed class StoreFile
        {
            public DateTimeOffset? LastRun { get; set; }

            public List<BookScore> Books { get; set; } = new();
        }
    }
}
