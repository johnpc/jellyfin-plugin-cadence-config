using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Folds the full book records fetched after a Hardcover search back into the search hits: hit order
    /// and hit fields win, the full record supplies what the search document never has (the audiobook
    /// running time) and fills any gap the document left (audiobook flag, description, genres). Pure.
    /// </summary>
    public static class SearchEnrichment
    {
        /// <summary>Applies the full records to the hits, by key.</summary>
        /// <param name="hits">The search hits, in rank order.</param>
        /// <param name="full">The full records for (some of) those hits.</param>
        /// <returns>The hits, enriched, in the same order.</returns>
        public static IReadOnlyList<CatalogBook> Apply(IReadOnlyList<CatalogBook> hits, IReadOnlyList<CatalogBook> full)
        {
            var byKey = full.GroupBy(b => b.Key).ToDictionary(g => g.Key, g => g.First());
            foreach (var hit in hits)
            {
                if (!byKey.TryGetValue(hit.Key, out var record))
                {
                    continue;
                }

                hit.AudioSeconds ??= record.AudioSeconds;
                hit.HasAudiobook ??= record.HasAudiobook;
                hit.Description ??= record.Description;
                if (hit.Genres.Count == 0)
                {
                    hit.Genres = record.Genres;
                }
            }

            return hits;
        }
    }
}
