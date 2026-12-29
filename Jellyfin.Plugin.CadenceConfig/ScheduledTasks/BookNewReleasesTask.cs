using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.ScheduledTasks
{
    /// <summary>
    /// Refreshes the Cadence "New from authors on Cadence" shelf: every library author's recent books from
    /// Hardcover, paced for its rate limit, at startup and every six hours. Discover requests only read the
    /// last result. Plumbing — the work is <see cref="BooksDiscoverService.RefreshNewReleasesAsync"/>.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class BookNewReleasesTask : IScheduledTask
    {
        private readonly BooksDiscoverService _service;
        private readonly ILogger<BookNewReleasesTask> _logger;

        /// <summary>Initializes a new instance of the <see cref="BookNewReleasesTask"/> class.</summary>
        /// <param name="service">The books Discover service.</param>
        /// <param name="logger">The logger.</param>
        public BookNewReleasesTask(BooksDiscoverService service, ILogger<BookNewReleasesTask> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <inheritdoc />
        public string Name => "Refresh new books from library authors";

        /// <inheritdoc />
        public string Key => "CadenceConfigBookNewReleases";

        /// <inheritdoc />
        public string Description => "Looks up recent audiobooks by every author in the Books library (Hardcover, paced) for the Cadence Discover books shelf.";

        /// <inheritdoc />
        public string Category => "Library";

        /// <inheritdoc />
        public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
        {
            return new[]
            {
                new TaskTriggerInfo { Type = TaskTriggerInfoType.StartupTrigger },
                new TaskTriggerInfo { Type = TaskTriggerInfoType.IntervalTrigger, IntervalTicks = TimeSpan.FromHours(6).Ticks },
            };
        }

        /// <inheritdoc />
        public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(progress);
            if (!await _service.RefreshNewReleasesAsync(progress, cancellationToken).ConfigureAwait(false))
            {
                _logger.LogInformation("New books from library authors: a refresh is already running; skipped.");
            }
        }
    }
}
