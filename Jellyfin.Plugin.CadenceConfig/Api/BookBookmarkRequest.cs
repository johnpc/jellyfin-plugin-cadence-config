namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>The body of a new bookmark.</summary>
    public sealed class BookBookmarkRequest
    {
        /// <summary>Gets or sets the part that was playing (a Jellyfin item id).</summary>
        public string? PartId { get; set; }

        /// <summary>Gets or sets the position inside the part, in seconds.</summary>
        public double PositionSeconds { get; set; }

        /// <summary>Gets or sets the position inside the whole book, in seconds.</summary>
        public double GlobalSeconds { get; set; }

        /// <summary>Gets or sets the chapter (or part) name at that moment, when known.</summary>
        public string? Chapter { get; set; }

        /// <summary>Gets or sets a note, when written straight away.</summary>
        public string? Note { get; set; }
    }
}
