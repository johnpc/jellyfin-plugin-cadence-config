using System;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Jellyfin.Plugin.CadenceConfig.Metrics;

namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>
    /// Remembers which user asked Cadence for which book, and puts the book on their shelf once the
    /// audiobook library has it. Resolution is lazy — it runs when the shelf is read, not on a timer.
    /// Every read-modify-write prunes requests older than <see cref="ShelfRequestStore.Ttl"/> and runs
    /// under one lock so two devices can't drop each other's writes.
    /// </summary>
    public sealed class ShelfRequestService
    {
        private readonly IShelfRequestRepository _repository;
        private readonly BookShelfService _shelf;
        private readonly Func<DateTimeOffset> _now;
        private readonly IMetrics _metrics;
        private readonly object _gate = new();

        /// <summary>Initializes a new instance of the <see cref="ShelfRequestService"/> class.</summary>
        /// <param name="repository">The persisted requests.</param>
        /// <param name="shelf">The bookshelves an answered request lands on.</param>
        /// <param name="now">The clock (UTC).</param>
        /// <param name="metrics">Where the stored pending count is reported.</param>
        public ShelfRequestService(IShelfRequestRepository repository, BookShelfService shelf, Func<DateTimeOffset> now, IMetrics metrics)
        {
            _repository = repository;
            _shelf = shelf;
            _now = now;
            _metrics = metrics;
        }

        /// <summary>Remembers that this user asked for this book (again: the request's time moves to now). A blank title is not remembered.</summary>
        /// <param name="userId">The caller.</param>
        /// <param name="title">The book title.</param>
        /// <param name="author">The author, or null.</param>
        public void Record(Guid userId, string? title, string? author)
        {
            if (RecentGrabs.KeyOf(title, author).Length == 0)
            {
                return;
            }

            var request = new ShelfRequest { UserId = userId, Title = title!.Trim(), Author = author, RequestedAt = _now() };
            lock (_gate)
            {
                Save(ShelfRequestStore.Upsert(LoadPruned(), request));
            }
        }

        /// <summary>Forgets this user's request for that book (the download itself is not cancelled). Idempotent.</summary>
        /// <param name="userId">The caller.</param>
        /// <param name="title">The book title.</param>
        /// <param name="author">The author, or null.</param>
        /// <returns>False for a blank title; true otherwise (pending or not).</returns>
        public bool Remove(Guid userId, string? title, string? author)
        {
            if (RecentGrabs.KeyOf(title, author).Length == 0)
            {
                return false;
            }

            lock (_gate)
            {
                var before = _repository.Load();
                var after = ShelfRequestStore.Remove(ShelfRequestStore.Prune(before, _now()), userId, title, author);
                SaveIfShrunk(before, after);
            }

            return true;
        }

        /// <summary>This user's pending requests, most recent first, without resolving them.</summary>
        /// <param name="userId">The caller.</param>
        /// <returns>The requests still waiting.</returns>
        public ShelfRequest[] PendingFor(Guid userId)
        {
            lock (_gate)
            {
                return ShelfRequestStore.ForUser(LoadPruned(), userId);
            }
        }

        /// <summary>
        /// Puts every book the library now has, among this user's requests, on their shelf and drops those
        /// requests (also when the book was already shelved). What is left is returned, most recent first.
        /// </summary>
        /// <param name="userId">The caller.</param>
        /// <param name="snapshot">The audiobook library.</param>
        /// <returns>What was added and what is still pending.</returns>
        public ShelfRequestResolution Resolve(Guid userId, AudiobookSnapshot snapshot)
        {
            lock (_gate)
            {
                var before = _repository.Load();
                var pruned = ShelfRequestStore.Prune(before, _now());
                var resolution = ShelfRequestResolution.Of(ShelfRequestStore.ForUser(pruned, userId), snapshot);
                var after = pruned;
                foreach (var match in resolution.Added)
                {
                    _shelf.Add(userId, match.ItemId);
                    after = ShelfRequestStore.Remove(after, userId, match.Request.Title, match.Request.Author);
                }

                SaveIfShrunk(before, after);
                return resolution;
            }
        }

        private ShelfRequest[] LoadPruned()
        {
            var requests = ShelfRequestStore.Prune(_repository.Load(), _now());
            _metrics.SetGauge(CadenceMetrics.ShelfRequestsPending, requests.Length);
            return requests;
        }

        private void SaveIfShrunk(ShelfRequest[] before, ShelfRequest[] after)
        {
            if (after.Length != before.Length)
            {
                Save(after);
            }
            else
            {
                _metrics.SetGauge(CadenceMetrics.ShelfRequestsPending, after.Length);
            }
        }

        private void Save(ShelfRequest[] requests)
        {
            _repository.Save(requests);
            _metrics.SetGauge(CadenceMetrics.ShelfRequestsPending, requests.Length);
        }
    }
}
