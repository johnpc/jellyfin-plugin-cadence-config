namespace Jellyfin.Plugin.CadenceConfig.Bookmarks
{
    /// <summary>What happened when a bookmark was added.</summary>
    public enum AddBookmarkOutcome
    {
        /// <summary>The bookmark was stored.</summary>
        Saved,

        /// <summary>The part id was not a Jellyfin item id (a GUID).</summary>
        InvalidPart,

        /// <summary>A position was negative or not a number.</summary>
        InvalidPosition,

        /// <summary>The chapter label was longer than <see cref="BookBookmarkStore.MaxChapterLength"/>.</summary>
        ChapterTooLong,

        /// <summary>The note was longer than <see cref="BookBookmarkStore.MaxNoteLength"/>.</summary>
        NoteTooLong,
    }
}
