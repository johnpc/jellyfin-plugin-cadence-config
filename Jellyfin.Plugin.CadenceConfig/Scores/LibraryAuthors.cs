using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>Reads a Jellyfin audiobook's author field ("Neil Strauss - contributor, Kevin Hart", "Philip K. Dick (Blade Runner)",
    /// "Gregory Hays/Roger Davis (Narrator)") into names and surnames, dropping roles and notes. Pure.</summary>
    public static class LibraryAuthors
    {
        /// <summary>Roles that are not the author of the work. A name carrying one of these — "Paul North - editor",
        /// "Roger Davis (Narrator)", "Neil Strauss - contributor" — is dropped, so "Karl Marx, Paul North - editor, Paul Reitter -
        /// translator" reduces to Karl Marx and a rated "Meditations" by some other Davis never agrees.</summary>
        private static readonly string[] Roles =
        {
            "contributor", "editor", "translator", "translated by", "introduction", "narrator", "narrated by", "adaptation", "adapted by", "foreword", "afterword",
            "illustrator", "illustrated by", "reader", "read by", "performer", "performed by", "compiler", "commentary",
        };

        /// <summary>The comparable surname of an author ("Erich Maria Remarque" → "remarque"; "Ezra Klein, Derek Thompson" → "klein").</summary>
        /// <param name="author">The raw author (the first of a list is used).</param>
        /// <returns>The lower-case surname, or empty.</returns>
        public static string Surname(string? author)
        {
            var all = Surnames(author);
            return all.Count == 0 ? string.Empty : all[0];
        }

        /// <summary>Every author's surname from a library author field: "Neil Strauss - contributor, Kevin Hart" → strauss, hart;
        /// roles and narrator notes are dropped.</summary>
        /// <param name="author">The raw author field.</param>
        /// <returns>Distinct lower-case surnames, in order.</returns>
        public static IReadOnlyList<string> Surnames(string? author)
        {
            var list = new List<string>();
            foreach (var name in Names(author))
            {
                var words = TitleNormalizer.Normalize(name).Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (words.Length > 0 && !list.Contains(words[^1], StringComparer.Ordinal))
                {
                    list.Add(words[^1]);
                }
            }

            return list;
        }

        /// <summary>The individual author names in a library author field, roles stripped ("Paul North - editor" → "Paul North").</summary>
        /// <param name="author">The raw author field.</param>
        /// <returns>The names.</returns>
        public static IReadOnlyList<string> Names(string? author)
        {
            if (string.IsNullOrWhiteSpace(author))
            {
                return Array.Empty<string>();
            }

            var names = new List<string>();
            foreach (var part in author.Split(',', ';', '&', '/'))
            {
                if (HasRole(part))
                {
                    continue;
                }

                var name = TitleNormalizer.Parenthetical().Replace(part, " ");
                var dash = name.IndexOf(" - ", StringComparison.Ordinal);
                if (dash >= 0)
                {
                    name = name[..dash];
                }

                name = TitleNormalizer.Spaces().Replace(name, " ").Trim();
                if (name.Length > 0 && !Roles.Contains(name.ToLowerInvariant()))
                {
                    names.Add(name);
                }
            }

            return names;
        }

        /// <summary>True when the entry's " - role" or parenthetical names a non-author role.</summary>
        private static bool HasRole(string part)
        {
            var lower = part.ToLowerInvariant();
            var dash = lower.IndexOf(" - ", StringComparison.Ordinal);
            var role = dash >= 0 ? lower[(dash + 3)..].Trim() : string.Empty;
            var paren = lower.IndexOf('(', StringComparison.Ordinal);
            var note = paren >= 0 ? lower[(paren + 1)..].TrimStart() : string.Empty;
            return Roles.Any(r => role.StartsWith(r, StringComparison.Ordinal) || note.StartsWith(r, StringComparison.Ordinal));
        }
    }
}
