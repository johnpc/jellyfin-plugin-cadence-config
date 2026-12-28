namespace Jellyfin.Plugin.CadenceConfig.Bookmarks
{
    /// <summary>What happened when a bookmark's note was changed.</summary>
    public enum NoteOutcome
    {
        /// <summary>The note was stored.</summary>
        Updated,

        /// <summary>No such bookmark of this user's in this book.</summary>
        NotFound,

        /// <summary>The note was longer than <see cref="BookBookmarkStore.MaxNoteLength"/>.</summary>
        NoteTooLong,
    }
}
