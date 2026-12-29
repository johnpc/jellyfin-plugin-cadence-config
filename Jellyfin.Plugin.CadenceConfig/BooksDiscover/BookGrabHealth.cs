namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Turns BookGrab's <c>/api/status</c> (or the lack of one) into the <see cref="BookGrabStatusResult"/> the
    /// client shows. BookGrab fails often — the MyAnonamouse session expires — and the user must see plainly
    /// that adding a book will not work right now and why. Pure.
    /// </summary>
    public static class BookGrabHealth
    {
        /// <summary>The status when no BookGrab URL is set.</summary>
        public static readonly BookGrabStatusResult NotConfigured = new()
        {
            State = BookGrabState.NotConfigured,
            Message = "Book requests aren't set up on this server",
            Hint = null,
        };

        /// <summary>The status when BookGrab did not answer.</summary>
        public static readonly BookGrabStatusResult Unreachable = new()
        {
            State = BookGrabState.Unreachable,
            Message = "BookGrab isn't reachable right now",
            Hint = "Check that BookGrab is running at the URL set in the CadenceConfig plugin settings.",
        };

        /// <summary>Maps a status answer; null means BookGrab did not answer usably.</summary>
        /// <param name="status">BookGrab's status, or null.</param>
        /// <returns>The result.</returns>
        public static BookGrabStatusResult From(BookGrabStatusResponse? status)
        {
            if (status == null)
            {
                return Unreachable;
            }

            if (!status.MamTokenConfigured)
            {
                return new BookGrabStatusResult
                {
                    State = BookGrabState.SessionProblem,
                    Message = "BookGrab has no MyAnonamouse session",
                    Hint = "Set a MyAnonamouse session token in BookGrab.",
                };
            }

            if (status.Keepalive is { Success: false } keepalive)
            {
                return new BookGrabStatusResult
                {
                    State = BookGrabState.SessionProblem,
                    Message = string.IsNullOrWhiteSpace(keepalive.Message) ? "BookGrab's MyAnonamouse session isn't valid" : keepalive.Message,
                    Hint = string.IsNullOrWhiteSpace(keepalive.Hint) ? null : keepalive.Hint,
                };
            }

            if (!status.TransmissionConfigured)
            {
                return new BookGrabStatusResult
                {
                    State = BookGrabState.TransmissionProblem,
                    Message = "BookGrab has no Transmission to download with",
                    Hint = "Set the Transmission URL in BookGrab.",
                };
            }

            return new BookGrabStatusResult { State = BookGrabState.Ready, Message = "Ready to add books", Hint = null };
        }
    }
}
