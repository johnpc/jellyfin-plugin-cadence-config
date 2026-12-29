using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>What a BookGrab search returned: listings on <see cref="BookGrabStatus.Ok"/>, otherwise the error.</summary>
    public sealed class BookGrabSearchResult
    {
        private BookGrabSearchResult(BookGrabStatus status, IReadOnlyList<BookGrabBook> books, BookGrabError? error)
        {
            Status = status;
            Books = books;
            Error = error;
        }

        /// <summary>Gets how the call went.</summary>
        public BookGrabStatus Status { get; }

        /// <summary>Gets the listings (empty unless <see cref="Status"/> is <see cref="BookGrabStatus.Ok"/>).</summary>
        public IReadOnlyList<BookGrabBook> Books { get; }

        /// <summary>Gets the error (null when <see cref="Status"/> is <see cref="BookGrabStatus.Ok"/>).</summary>
        public BookGrabError? Error { get; }

        /// <summary>A successful search.</summary>
        /// <param name="books">The listings.</param>
        /// <returns>The result.</returns>
        public static BookGrabSearchResult Ok(IReadOnlyList<BookGrabBook> books) => new(BookGrabStatus.Ok, books, null);

        /// <summary>BookGrab's own refusal.</summary>
        /// <param name="error">The envelope.</param>
        /// <returns>The result.</returns>
        public static BookGrabSearchResult Rejected(BookGrabError error) => new(BookGrabStatus.Rejected, Array.Empty<BookGrabBook>(), error);

        /// <summary>BookGrab did not answer usably.</summary>
        /// <returns>The result.</returns>
        public static BookGrabSearchResult Unreachable() => new(BookGrabStatus.Unreachable, Array.Empty<BookGrabBook>(), BookGrabError.Unreachable);
    }
}
