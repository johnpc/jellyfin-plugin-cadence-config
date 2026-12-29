using System;
using System.Collections.Generic;
using System.Linq;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;

namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>
    /// The decision of one shelf read: which of a user's pending requests the audiobook library now
    /// answers (<see cref="Added"/> — they go on the shelf and are dropped) and which are still
    /// <see cref="Pending"/>. Pure: a request is answered when <see cref="AudiobookSnapshot.Find"/> places
    /// its title and author; whether the book was already on the shelf does not matter — the request is done.
    /// </summary>
    public sealed class ShelfRequestResolution
    {
        /// <summary>Initializes a new instance of the <see cref="ShelfRequestResolution"/> class.</summary>
        /// <param name="added">The requests the library answers, with their items.</param>
        /// <param name="pending">The requests still waiting, in the order given.</param>
        public ShelfRequestResolution(IReadOnlyList<ShelfRequestMatch> added, ShelfRequest[] pending)
        {
            Added = added;
            Pending = pending;
        }

        /// <summary>Gets the requests the library answers, each with the item that goes on the shelf.</summary>
        public IReadOnlyList<ShelfRequestMatch> Added { get; }

        /// <summary>Gets the requests the library does not answer yet.</summary>
        public ShelfRequest[] Pending { get; }

        /// <summary>Gets the item ids to put on the shelf.</summary>
        public IEnumerable<string> AddedItemIds => Added.Select(m => m.ItemId);

        /// <summary>Splits a user's pending requests by whether the library has the book now.</summary>
        /// <param name="pending">The user's pending requests, in the order they should stay in.</param>
        /// <param name="snapshot">The audiobook library.</param>
        /// <returns>The resolution.</returns>
        public static ShelfRequestResolution Of(IEnumerable<ShelfRequest>? pending, AudiobookSnapshot snapshot)
        {
            var added = new List<ShelfRequestMatch>();
            var waiting = new List<ShelfRequest>();
            foreach (var request in pending ?? Array.Empty<ShelfRequest>())
            {
                if (snapshot.Find(request.Title, request.Author) is { } itemId)
                {
                    added.Add(new ShelfRequestMatch(request, itemId));
                }
                else
                {
                    waiting.Add(request);
                }
            }

            return new ShelfRequestResolution(added, waiting.ToArray());
        }
    }
}
