using System;
using System.Collections.Generic;
using System.Linq;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Jellyfin.Plugin.CadenceConfig.Storyteller;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// The audiobooks Cadence has, indexed for the on-Cadence check. A book is found by its normalized
    /// title (<see cref="BookMatcher.Normalize"/> over the album tag and the item name — exact first, then
    /// subtitle-tolerant) and, when both sides name an author, an author name token in common
    /// (<see cref="BookMatcher.AuthorTokens"/>), so "Dune" by Herbert never matches a different "Dune".
    /// Parts are ordered so a hit is the book's first part. Built once per library enumeration and reused.
    /// </summary>
    public sealed class AudiobookSnapshot
    {
        /// <summary>An empty library (nothing is on Cadence).</summary>
        public static readonly AudiobookSnapshot Empty = new(Array.Empty<AudiobookEntry>());

        private readonly List<(string Title, AudiobookEntry Entry)> _titles = new();
        private readonly Dictionary<string, List<AudiobookEntry>> _byTitle = new(StringComparer.Ordinal);
        private readonly List<string> _authors = new();

        /// <summary>Initializes a new instance of the <see cref="AudiobookSnapshot"/> class.</summary>
        /// <param name="entries">Every AudioBook item, any order.</param>
        public AudiobookSnapshot(IEnumerable<AudiobookEntry> entries)
        {
            var seenAuthors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in entries.OrderBy(e => e.IndexNumber ?? 0).ThenBy(e => e.Name, StringComparer.Ordinal))
            {
                foreach (var title in new[] { entry.Album, entry.Name }.Select(BookMatcher.Normalize).Where(t => t.Length > 0).Distinct(StringComparer.Ordinal))
                {
                    _titles.Add((title, entry));
                    if (!_byTitle.TryGetValue(title, out var list))
                    {
                        list = new List<AudiobookEntry>();
                        _byTitle[title] = list;
                    }

                    list.Add(entry);
                }

                foreach (var name in LibraryAuthors.Names(entry.Author))
                {
                    if (seenAuthors.Add(name))
                    {
                        _authors.Add(name);
                    }
                }
            }
        }

        /// <summary>Gets how many AudioBook items are indexed (parts, not books).</summary>
        public int Count => _titles.Select(t => t.Entry.ItemId).Distinct(StringComparer.OrdinalIgnoreCase).Count();

        /// <summary>Gets the distinct author names of the library's audiobooks, roles stripped, in part order (loose files and first parts before later parts).</summary>
        public IReadOnlyList<string> AuthorNames => _authors;

        /// <summary>The first part of the audiobook with that title (and an agreeing author), or null when Cadence lacks it.</summary>
        /// <param name="title">The book title as Open Library writes it.</param>
        /// <param name="author">The author, or null when unknown.</param>
        /// <returns>The Jellyfin item id, or null.</returns>
        public string? Find(string? title, string? author)
        {
            var wanted = BookMatcher.Normalize(title);
            if (wanted.Length == 0)
            {
                return null;
            }

            var tokens = BookMatcher.AuthorTokens(author);
            if (_byTitle.TryGetValue(wanted, out var exact))
            {
                var hit = exact.FirstOrDefault(e => AuthorsAgree(tokens, e));
                if (hit != null)
                {
                    return hit.ItemId;
                }
            }

            return _titles
                .Where(t => Tolerant(wanted, t.Title) && AuthorsAgree(tokens, t.Entry))
                .OrderByDescending(t => Math.Min(t.Title.Length, wanted.Length))
                .Select(t => t.Entry.ItemId)
                .FirstOrDefault();
        }

        private static bool AuthorsAgree(HashSet<string> wanted, AudiobookEntry entry)
        {
            var theirs = BookMatcher.AuthorTokens(entry.Author);
            return wanted.Count == 0 || theirs.Count == 0 || wanted.Overlaps(theirs);
        }

        /// <summary>Subtitle tolerance: "the fourth turning an american prophecy" vs "the fourth turning" (4+ characters shared).</summary>
        private static bool Tolerant(string a, string b)
        {
            var shorter = a.Length < b.Length ? a : b;
            var longer = ReferenceEquals(shorter, a) ? b : a;
            return shorter.Length >= 4 && longer.StartsWith(shorter + " ", StringComparison.Ordinal);
        }
    }
}
