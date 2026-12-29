using System;
using System.Collections.Concurrent;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Remembers which Hardcover author id a library author name resolved to (or that it resolved to
    /// none), so a repeat "New from authors" scan spends one request per author instead of two.
    /// Names are compared trimmed and case-insensitively. Clock-injected.
    /// </summary>
    public sealed class AuthorIdCache
    {
        /// <summary>How long a resolution is trusted.</summary>
        public static readonly TimeSpan Ttl = TimeSpan.FromHours(24);

        private readonly ConcurrentDictionary<string, (DateTimeOffset At, long? Id)> _entries = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>The remembered resolution, when fresh.</summary>
        /// <param name="author">The author name.</param>
        /// <param name="now">The clock.</param>
        /// <param name="id">The id, or null when the author resolved to none.</param>
        /// <returns>True when a fresh entry exists.</returns>
        public bool TryGet(string author, DateTimeOffset now, out long? id)
        {
            if (_entries.TryGetValue(author.Trim(), out var e) && now - e.At < Ttl)
            {
                id = e.Id;
                return true;
            }

            id = null;
            return false;
        }

        /// <summary>Remembers a resolution.</summary>
        /// <param name="author">The author name.</param>
        /// <param name="id">The id, or null for "no such author".</param>
        /// <param name="now">The clock.</param>
        public void Put(string author, long? id, DateTimeOffset now) => _entries[author.Trim()] = (now, id);
    }
}
