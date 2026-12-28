namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>The body of a note change. A blank note clears it.</summary>
    public sealed class BookBookmarkNoteRequest
    {
        /// <summary>Gets or sets the note.</summary>
        public string? Note { get; set; }
    }
}
