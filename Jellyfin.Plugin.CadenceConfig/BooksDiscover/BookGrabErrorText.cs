using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Puts a BookGrab failure into one sentence that names the cause — the user must see clearly that
    /// adding failed and why, not a bare code. BookGrab's own words follow an em dash when it had any. Pure.
    /// </summary>
    public static class BookGrabErrorText
    {
        /// <summary>The sentence for an error envelope (a null envelope reads as unreachable).</summary>
        /// <param name="error">BookGrab's error, or the synthesized unreachable one.</param>
        /// <returns>The sentence.</returns>
        public static string Sentence(BookGrabError? error)
        {
            var code = error?.Code ?? string.Empty;
            var parts = new List<string?>();
            switch (code.ToUpperInvariant())
            {
                case "MAM_AUTH":
                    parts.Add("BookGrab's MyAnonamouse session isn't valid");
                    parts.Add(error!.Hint);
                    break;
                case "MAM_NOT_CONFIGURED":
                    parts.Add("BookGrab has no MyAnonamouse token");
                    break;
                case "MAM_UPSTREAM":
                    parts.Add("MyAnonamouse didn't answer");
                    break;
                case "TRANSMISSION_UPSTREAM":
                    parts.Add("The download client (Transmission) couldn't take it");
                    break;
                case "BAD_REQUEST":
                    parts.Add("BookGrab rejected the request");
                    break;
                default:
                    parts.Add("BookGrab isn't reachable right now");
                    break;
            }

            parts.Add(error?.Error);
            return string.Join(" — ", parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()).Distinct(StringComparer.Ordinal));
        }

        /// <summary>The 502 body for a failed grab: the sentence, BookGrab's code (or <c>UNREACHABLE</c>) and hint.</summary>
        /// <param name="error">BookGrab's error, or null when unreachable.</param>
        /// <returns>The failure.</returns>
        public static BookGrabFailure Failure(BookGrabError? error)
        {
            var e = error ?? BookGrabError.Unreachable;
            return new BookGrabFailure
            {
                Error = Sentence(e),
                Code = string.IsNullOrWhiteSpace(e.Code) ? BookGrabError.Unreachable.Code : e.Code,
                Hint = string.IsNullOrWhiteSpace(e.Hint) ? null : e.Hint,
            };
        }
    }
}
