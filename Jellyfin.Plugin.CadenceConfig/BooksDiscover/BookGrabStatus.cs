namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>How a call to BookGrab went.</summary>
    public enum BookGrabStatus
    {
        /// <summary>BookGrab answered 2xx with the expected JSON.</summary>
        Ok,

        /// <summary>BookGrab answered with its own error envelope (<c>{ error, code, hint }</c>) — MAM session, bad request, Transmission down.</summary>
        Rejected,

        /// <summary>BookGrab could not be reached, timed out, or answered with something other than its JSON.</summary>
        Unreachable,
    }
}
