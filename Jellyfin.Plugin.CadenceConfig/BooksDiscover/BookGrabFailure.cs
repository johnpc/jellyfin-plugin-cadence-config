namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary><c>POST /Cadence/Books/Discover/Grab</c> → 502: why the grab failed, in words plus BookGrab's code and hint.</summary>
    public sealed class BookGrabFailure
    {
        /// <summary>Gets or sets the human sentence naming the cause.</summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>Gets or sets BookGrab's code (<c>MAM_AUTH</c>, <c>TRANSMISSION_UPSTREAM</c>, …) or <c>UNREACHABLE</c>.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets BookGrab's hint for the admin, or null.</summary>
        public string? Hint { get; set; }
    }
}
