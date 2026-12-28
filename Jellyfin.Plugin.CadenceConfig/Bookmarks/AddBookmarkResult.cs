namespace Jellyfin.Plugin.CadenceConfig.Bookmarks
{
    /// <summary>The result of adding a bookmark: the outcome, and the stored bookmark when saved.</summary>
    public sealed class AddBookmarkResult
    {
        /// <summary>Initializes a new instance of the <see cref="AddBookmarkResult"/> class.</summary>
        /// <param name="outcome">What happened.</param>
        /// <param name="bookmark">The stored bookmark (only for <see cref="AddBookmarkOutcome.Saved"/>).</param>
        public AddBookmarkResult(AddBookmarkOutcome outcome, BookBookmark? bookmark)
        {
            Outcome = outcome;
            Bookmark = bookmark;
        }

        /// <summary>Gets what happened.</summary>
        public AddBookmarkOutcome Outcome { get; }

        /// <summary>Gets the stored bookmark, or null when nothing was saved.</summary>
        public BookBookmark? Bookmark { get; }
    }
}
