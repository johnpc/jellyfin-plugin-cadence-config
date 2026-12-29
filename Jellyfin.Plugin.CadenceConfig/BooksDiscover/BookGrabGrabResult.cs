namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>What a BookGrab grab returned: the acknowledgement on <see cref="BookGrabStatus.Ok"/>, otherwise the error.</summary>
    public sealed class BookGrabGrabResult
    {
        private BookGrabGrabResult(BookGrabStatus status, BookGrabResult? result, BookGrabError? error)
        {
            Status = status;
            Result = result;
            Error = error;
        }

        /// <summary>Gets how the call went.</summary>
        public BookGrabStatus Status { get; }

        /// <summary>Gets the acknowledgement (null unless <see cref="Status"/> is <see cref="BookGrabStatus.Ok"/>).</summary>
        public BookGrabResult? Result { get; }

        /// <summary>Gets the error (null when <see cref="Status"/> is <see cref="BookGrabStatus.Ok"/>).</summary>
        public BookGrabError? Error { get; }

        /// <summary>A queued grab.</summary>
        /// <param name="duplicate">Whether Transmission already had it.</param>
        /// <param name="message">BookGrab's message.</param>
        /// <returns>The result.</returns>
        public static BookGrabGrabResult Ok(bool duplicate, string message) =>
            new(BookGrabStatus.Ok, new BookGrabResult { Duplicate = duplicate, Message = message }, null);

        /// <summary>BookGrab's own refusal.</summary>
        /// <param name="error">The envelope.</param>
        /// <returns>The result.</returns>
        public static BookGrabGrabResult Rejected(BookGrabError error) => new(BookGrabStatus.Rejected, null, error);

        /// <summary>BookGrab did not answer usably.</summary>
        /// <returns>The result.</returns>
        public static BookGrabGrabResult Unreachable() => new(BookGrabStatus.Unreachable, null, BookGrabError.Unreachable);
    }
}
