namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>The service's answer to a grab: a <see cref="GrabStatus"/> with the acknowledgement or the failure that goes with it.</summary>
    public sealed class GrabOutcome
    {
        private GrabOutcome(GrabStatus status, BookGrabResult? result, BookGrabFailure? failure)
        {
            Status = status;
            Result = result;
            Failure = failure;
        }

        /// <summary>Gets how it ended.</summary>
        public GrabStatus Status { get; }

        /// <summary>Gets BookGrab's acknowledgement (only when <see cref="GrabStatus.Queued"/>).</summary>
        public BookGrabResult? Result { get; }

        /// <summary>Gets the 502 body (only when <see cref="GrabStatus.Failed"/>).</summary>
        public BookGrabFailure? Failure { get; }

        /// <summary>No BookGrab configured.</summary>
        /// <returns>The outcome.</returns>
        public static GrabOutcome NotConfigured() => new(GrabStatus.NotConfigured, null, null);

        /// <summary>Queued.</summary>
        /// <param name="result">The acknowledgement.</param>
        /// <returns>The outcome.</returns>
        public static GrabOutcome Queued(BookGrabResult result) => new(GrabStatus.Queued, result, null);

        /// <summary>Failed.</summary>
        /// <param name="failure">The 502 body.</param>
        /// <returns>The outcome.</returns>
        public static GrabOutcome Failed(BookGrabFailure failure) => new(GrabStatus.Failed, null, failure);
    }
}
