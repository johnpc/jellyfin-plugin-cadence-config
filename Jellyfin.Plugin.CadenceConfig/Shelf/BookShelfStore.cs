using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>
    /// Pure operations over the persisted shelf list: list a user's shelf, add, add many, remove. Each
    /// mutation returns a NEW array (the caller persists it). One entry per (user, item); adding an
    /// item that is already shelved keeps the original entry, so <c>AddedAt</c> never moves.
    /// </summary>
    public static class BookShelfStore
    {
        /// <summary>The books on one user's shelf, most recently added first.</summary>
        /// <param name="entries">Every stored entry.</param>
        /// <param name="userId">The user.</param>
        /// <returns>That user's shelf only.</returns>
        public static ShelfEntry[] ForUser(IEnumerable<ShelfEntry>? entries, Guid userId)
        {
            return (entries ?? Array.Empty<ShelfEntry>())
                .Where(e => e.UserId == userId)
                .OrderByDescending(e => e.AddedAt)
                .ToArray();
        }

        /// <summary>One user's entry for one item, or null.</summary>
        /// <param name="entries">Every stored entry.</param>
        /// <param name="userId">The user.</param>
        /// <param name="itemId">The item.</param>
        /// <returns>The entry, or null when the item is not on that user's shelf.</returns>
        public static ShelfEntry? Find(IEnumerable<ShelfEntry>? entries, Guid userId, Guid itemId)
        {
            return (entries ?? Array.Empty<ShelfEntry>()).FirstOrDefault(e => e.UserId == userId && e.ItemId == itemId);
        }

        /// <summary>
        /// The list with this entry added, unless the (user, item) is already shelved — then the list is
        /// returned unchanged and <c>Stored</c> is the EXISTING entry (its <c>AddedAt</c> untouched).
        /// </summary>
        /// <param name="entries">Every stored entry.</param>
        /// <param name="entry">The entry to add.</param>
        /// <returns>The resulting list, the entry now on the shelf, and whether anything was added.</returns>
        public static (ShelfEntry[] Entries, ShelfEntry Stored, bool Added) Add(IEnumerable<ShelfEntry>? entries, ShelfEntry entry)
        {
            var list = (entries ?? Array.Empty<ShelfEntry>()).ToArray();
            if (Find(list, entry.UserId, entry.ItemId) is { } existing)
            {
                return (list, existing, false);
            }

            return (list.Append(entry).ToArray(), entry, true);
        }

        /// <summary>
        /// The list with every item not yet on this user's shelf added, all stamped <paramref name="addedAt"/>,
        /// in the order given (duplicates in the input are added once). Items already shelved are left as they are.
        /// </summary>
        /// <param name="entries">Every stored entry.</param>
        /// <param name="userId">The user.</param>
        /// <param name="itemIds">The items to make sure are on the shelf.</param>
        /// <param name="addedAt">The time stamped on each new entry.</param>
        /// <returns>A new array.</returns>
        public static ShelfEntry[] AddMany(IEnumerable<ShelfEntry>? entries, Guid userId, IEnumerable<Guid> itemIds, DateTimeOffset addedAt)
        {
            var list = (entries ?? Array.Empty<ShelfEntry>()).ToList();
            var shelved = new HashSet<Guid>(list.Where(e => e.UserId == userId).Select(e => e.ItemId));
            foreach (var itemId in itemIds)
            {
                if (shelved.Add(itemId))
                {
                    list.Add(new ShelfEntry { UserId = userId, ItemId = itemId, AddedAt = addedAt });
                }
            }

            return list.ToArray();
        }

        /// <summary>The list without this (user, item) entry. A no-op when absent.</summary>
        /// <param name="entries">Every stored entry.</param>
        /// <param name="userId">The user.</param>
        /// <param name="itemId">The item.</param>
        /// <returns>A new array.</returns>
        public static ShelfEntry[] Remove(IEnumerable<ShelfEntry>? entries, Guid userId, Guid itemId)
        {
            return (entries ?? Array.Empty<ShelfEntry>())
                .Where(e => !(e.UserId == userId && e.ItemId == itemId))
                .ToArray();
        }
    }
}
