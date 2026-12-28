namespace Jellyfin.Plugin.CadenceConfig.Ratings
{
    /// <summary>
    /// Where the rating list lives. The service does every read-modify-write under its own lock, so an
    /// implementation only has to load and save the whole list atomically.
    /// </summary>
    public interface IBookRatingRepository
    {
        /// <summary>Every stored rating (empty when nothing has been stored yet).</summary>
        /// <returns>The ratings.</returns>
        BookRating[] Load();

        /// <summary>Replaces every stored rating.</summary>
        /// <param name="ratings">The complete list to persist.</param>
        void Save(BookRating[] ratings);
    }
}
