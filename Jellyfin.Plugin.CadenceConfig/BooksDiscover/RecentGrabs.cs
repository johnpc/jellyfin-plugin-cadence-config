using System;
using System.Collections.Concurrent;
using System.Linq;
using Jellyfin.Plugin.CadenceConfig.Storyteller;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// The books this plugin asked BookGrab to fetch in the last <see cref="Ttl"/>, by title and author.
    /// There is no Transmission read-back, so this memory is what lets a just-grabbed book read as
    /// "being added to Cadence" instead of "not on Cadence yet". Process memory; a restart forgets.
    /// </summary>
    public sealed class RecentGrabs
    {
        /// <summary>How long a grab is remembered.</summary>
        public static readonly TimeSpan Ttl = TimeSpan.FromHours(24);

        private readonly Func<DateTimeOffset> _now;
        private readonly ConcurrentDictionary<string, DateTimeOffset> _grabs = new(StringComparer.Ordinal);

        /// <summary>Initializes a new instance of the <see cref="RecentGrabs"/> class.</summary>
        /// <param name="now">The clock.</param>
        public RecentGrabs(Func<DateTimeOffset> now)
        {
            _now = now;
        }

        /// <summary>The key two (title, author) pairs are compared under: the normalized title and the author's name tokens.</summary>
        /// <param name="title">The title.</param>
        /// <param name="author">The author, or null.</param>
        /// <returns>The key (empty for a blank title).</returns>
        public static string KeyOf(string? title, string? author)
        {
            var t = BookMatcher.Normalize(title);
            return t.Length == 0 ? string.Empty : t + "|" + string.Join(" ", BookMatcher.AuthorTokens(author).OrderBy(x => x, StringComparer.Ordinal));
        }

        /// <summary>Remembers a grab (a blank title is not remembered).</summary>
        /// <param name="title">The title.</param>
        /// <param name="author">The author, or null.</param>
        public void Record(string? title, string? author)
        {
            var key = KeyOf(title, author);
            if (key.Length > 0)
            {
                _grabs[key] = _now();
            }

            Prune();
        }

        /// <summary>Whether that book was grabbed within <see cref="Ttl"/>.</summary>
        /// <param name="title">The title.</param>
        /// <param name="author">The author, or null.</param>
        /// <returns>True when recently grabbed.</returns>
        public bool Contains(string? title, string? author)
        {
            var key = KeyOf(title, author);
            return key.Length > 0 && _grabs.TryGetValue(key, out var at) && _now() - at < Ttl;
        }

        private void Prune()
        {
            var now = _now();
            foreach (var stale in _grabs.Where(g => now - g.Value >= Ttl).Select(g => g.Key).ToList())
            {
                _grabs.TryRemove(stale, out _);
            }
        }
    }
}
