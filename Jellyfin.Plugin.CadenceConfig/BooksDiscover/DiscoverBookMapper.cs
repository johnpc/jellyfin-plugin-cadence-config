namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Turns a catalog book into a Discover card: looks the audiobook up on Cadence, asks the recent grabs,
    /// and lets <see cref="BookAvailabilityRule"/> decide. Pure over its inputs.
    /// </summary>
    public static class DiscoverBookMapper
    {
        /// <summary>Decorates a book.</summary>
        /// <param name="book">The catalog book.</param>
        /// <param name="library">What Cadence has.</param>
        /// <param name="grabs">What the plugin recently asked BookGrab for.</param>
        /// <returns>The card.</returns>
        public static DiscoverBook Map(CatalogBook book, AudiobookSnapshot library, RecentGrabs grabs)
        {
            var card = new DiscoverBook();
            Fill(card, book, library, grabs);
            return card;
        }

        /// <summary>Decorates a book for the detail page, description included.</summary>
        /// <param name="book">The catalog book.</param>
        /// <param name="library">What Cadence has.</param>
        /// <param name="grabs">What the plugin recently asked BookGrab for.</param>
        /// <returns>The detail.</returns>
        public static DiscoverBookDetail Detail(CatalogBook book, AudiobookSnapshot library, RecentGrabs grabs)
        {
            var detail = new DiscoverBookDetail { Description = book.Description };
            Fill(detail, book, library, grabs);
            return detail;
        }

        private static void Fill(DiscoverBook card, CatalogBook book, AudiobookSnapshot library, RecentGrabs grabs)
        {
            var itemId = library.Find(book.Title, book.Author);
            card.Source = book.Source;
            card.Key = book.Key;
            card.Title = book.Title;
            card.Author = book.Author;
            card.Cover = book.CoverUrl;
            card.Year = book.Year;
            card.ReleaseDate = book.ReleaseDate;
            card.Readers = book.Readers;
            card.Rating = book.Rating;
            card.RatingsCount = book.RatingsCount;
            card.HasAudiobook = book.HasAudiobook;
            card.AudioSeconds = book.AudioSeconds;
            card.Genres = book.Genres;
            card.Url = book.Url;
            card.Availability = BookAvailabilityRule.Resolve(itemId, grabs.Contains(book.Title, book.Author));
            card.JellyfinItemId = itemId;
        }
    }
}
