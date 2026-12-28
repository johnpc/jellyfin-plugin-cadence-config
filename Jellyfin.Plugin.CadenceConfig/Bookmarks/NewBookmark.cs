namespace Jellyfin.Plugin.CadenceConfig.Bookmarks
{
    /// <summary>What the client sends to mark a moment: the part playing, where in it, where in the book, and optional labels.</summary>
    public sealed class NewBookmark
    {
        /// <summary>Gets or sets the part that was playing, as sent on the wire.</summary>
        public string? PartId { get; set; }

        /// <summary>Gets or sets the position inside the part, in seconds.</summary>
        public double PositionSeconds { get; set; }

        /// <summary>Gets or sets the position inside the whole book, in seconds.</summary>
        public double GlobalSeconds { get; set; }

        /// <summary>Gets or sets the chapter (or part) name at that moment, when known.</summary>
        public string? Chapter { get; set; }

        /// <summary>Gets or sets the note, when the user wrote one straight away.</summary>
        public string? Note { get; set; }
    }
}
