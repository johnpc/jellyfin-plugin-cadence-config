using System;
using System.Collections.Generic;
using System.Linq;
using Jellyfin.Plugin.CadenceConfig.Api;
using Jellyfin.Plugin.CadenceConfig.Metrics;

namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>
    /// Per-user bookshelves: list, add, add many, remove. Validates input, stamps the time, and
    /// serialises every read-modify-write on one lock so concurrent writes from two devices can't
    /// drop each other. Adding is idempotent: a book already on the shelf keeps its original entry.
    /// </summary>
    public sealed class BookShelfService
    {
        /// <summary>The most ids one batch add accepts (the client seeds a shelf once; a bigger body is a bug).</summary>
        public const int MaxBatch = 500;

        private readonly IBookShelfRepository _repository;
        private readonly Func<DateTimeOffset> _now;
        private readonly IMetrics _metrics;
        private readonly object _gate = new();

        /// <summary>Initializes a new instance of the <see cref="BookShelfService"/> class.</summary>
        /// <param name="repository">The persisted list.</param>
        /// <param name="now">The clock (UTC).</param>
        /// <param name="metrics">Where the stored count is reported.</param>
        public BookShelfService(IBookShelfRepository repository, Func<DateTimeOffset> now, IMetrics metrics)
        {
            _repository = repository;
            _now = now;
            _metrics = metrics;
        }

        /// <summary>Everything on this user's shelf, most recently added first.</summary>
        /// <param name="userId">The caller.</param>
        /// <returns>The caller's shelf only.</returns>
        public ShelfEntry[] ListFor(Guid userId)
        {
            lock (_gate)
            {
                return BookShelfStore.ForUser(Load(), userId);
            }
        }

        /// <summary>Puts a book on the caller's shelf. Already shelved → the existing entry, nothing written.</summary>
        /// <param name="userId">The caller.</param>
        /// <param name="itemId">The item id as sent on the wire.</param>
        /// <returns>The outcome, with the entry now on the shelf.</returns>
        public ShelfAddResult Add(Guid userId, string? itemId)
        {
            if (ItemIds.Parse(itemId) is not { } item)
            {
                return new ShelfAddResult(ShelfAddOutcome.InvalidItem, null);
            }

            var candidate = new ShelfEntry { UserId = userId, ItemId = item, AddedAt = _now() };
            lock (_gate)
            {
                var (entries, stored, added) = BookShelfStore.Add(Load(), candidate);
                if (added)
                {
                    Save(entries);
                }

                return new ShelfAddResult(added ? ShelfAddOutcome.Added : ShelfAddOutcome.AlreadyOnShelf, stored);
            }
        }

        /// <summary>
        /// Puts every book not yet shelved on the caller's shelf in one write. All or nothing: a single
        /// malformed id, or more than <see cref="MaxBatch"/> ids, writes nothing.
        /// </summary>
        /// <param name="userId">The caller.</param>
        /// <param name="itemIds">The item ids as sent on the wire.</param>
        /// <returns>The outcome, with the caller's whole shelf when saved.</returns>
        public ShelfAddManyResult AddMany(Guid userId, IEnumerable<string?>? itemIds)
        {
            var raw = (itemIds ?? Array.Empty<string?>()).ToArray();
            if (raw.Length > MaxBatch)
            {
                return new ShelfAddManyResult(ShelfAddManyOutcome.TooMany, null);
            }

            var parsed = raw.Select(ItemIds.Parse).ToArray();
            if (parsed.Any(id => id == null))
            {
                return new ShelfAddManyResult(ShelfAddManyOutcome.InvalidItem, null);
            }

            var items = parsed.Select(id => id!.Value).ToArray();
            var addedAt = _now();
            lock (_gate)
            {
                var before = Load();
                var after = BookShelfStore.AddMany(before, userId, items, addedAt);
                if (after.Length != before.Length)
                {
                    Save(after);
                }

                return new ShelfAddManyResult(ShelfAddManyOutcome.Saved, BookShelfStore.ForUser(after, userId));
            }
        }

        /// <summary>Takes a book off the caller's shelf. Idempotent.</summary>
        /// <param name="userId">The caller.</param>
        /// <param name="itemId">The item id as sent on the wire.</param>
        /// <returns>False when the item id is not a GUID; true otherwise (shelved or not).</returns>
        public bool Remove(Guid userId, string? itemId)
        {
            if (ItemIds.Parse(itemId) is not { } item)
            {
                return false;
            }

            lock (_gate)
            {
                var before = Load();
                var after = BookShelfStore.Remove(before, userId, item);
                if (after.Length != before.Length)
                {
                    Save(after);
                }
            }

            return true;
        }

        private ShelfEntry[] Load()
        {
            var entries = _repository.Load();
            _metrics.SetGauge(CadenceMetrics.ShelfTotal, entries.Length);
            return entries;
        }

        private void Save(ShelfEntry[] entries)
        {
            _repository.Save(entries);
            _metrics.SetGauge(CadenceMetrics.ShelfTotal, entries.Length);
        }
    }
}
