using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// BookGrab's error envelope (<c>{ error, code, hint }</c>) as it comes off the wire. The client never sees
    /// it raw — <see cref="BookGrabErrorText"/> turns it into a sentence that names the cause.
    /// </summary>
    public sealed class BookGrabError
    {
        /// <summary>The envelope used when BookGrab could not be reached or did not answer with its JSON.</summary>
        public static readonly BookGrabError Unreachable = new()
        {
            Error = string.Empty,
            Code = "UNREACHABLE",
            Hint = "Check that BookGrab is running at the URL set in the CadenceConfig plugin settings.",
        };

        /// <summary>Gets or sets BookGrab's own words about the error.</summary>
        [JsonPropertyName("error")]
        public string Error { get; set; } = string.Empty;

        /// <summary>Gets or sets the machine code (e.g. <c>MAM_AUTH</c>, <c>TRANSMISSION_UPSTREAM</c>).</summary>
        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the hint for the admin, or null.</summary>
        [JsonPropertyName("hint")]
        public string? Hint { get; set; }
    }
}
