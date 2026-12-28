namespace Jellyfin.Plugin.CadenceConfig.Bookmarks
{
    /// <summary>The result of changing a note: the outcome, and the bookmark as now stored when updated.</summary>
    public sealed class NoteResult
    {
        /// <summary>Initializes a new instance of the <see cref="NoteResult"/> class.</summary>
        /// <param name="outcome">What happened.</param>
        /// <param name="bookmark">The bookmark as stored (only for <see cref="NoteOutcome.Updated"/>).</param>
        public NoteResult(NoteOutcome outcome, BookBookmark? bookmark)
        {
            Outcome = outcome;
            Bookmark = bookmark;
        }

        /// <summary>Gets what happened.</summary>
        public NoteOutcome Outcome { get; }

        /// <summary>Gets the bookmark as now stored, or null when nothing changed.</summary>
        public BookBookmark? Bookmark { get; }
    }
}
