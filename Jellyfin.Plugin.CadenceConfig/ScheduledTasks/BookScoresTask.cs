using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Scores;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.ScheduledTasks
{
    /// <summary>
    /// Refreshes the community book scores (Hardcover, then Open Library) once a day. Only stale entries
    /// are re-read, so the daily run costs a handful of requests once the library has been scored.
    /// Thin: the work is <see cref="ScoreRefreshService"/>.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class BookScoresTask : IScheduledTask
    {
        private readonly ScoreRefreshService _service;
        private readonly ILogger<BookScoresTask> _logger;

        /// <summary>Initializes a new instance of the <see cref="BookScoresTask"/> class.</summary>
        /// <param name="service">The refresh engine.</param>
        /// <param name="logger">The logger.</param>
        public BookScoresTask(ScoreRefreshService service, ILogger<BookScoresTask> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <inheritdoc />
        public string Name => "Refresh community book scores";

        /// <inheritdoc />
        public string Key => "CadenceConfigBookScores";

        /// <inheritdoc />
        public string Description => "Looks up each audiobook's average rating on Hardcover (with your API token) or Open Library, for the Cadence client's Books list.";

        /// <inheritdoc />
        public string Category => "Library";

        /// <inheritdoc />
        public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
        {
            return new[]
            {
                new TaskTriggerInfo
                {
                    Type = TaskTriggerInfoType.IntervalTrigger,
                    IntervalTicks = TimeSpan.FromHours(24).Ticks,
                },
            };
        }

        /// <inheritdoc />
        public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(progress);
            if (!Plugin.GetConfiguration().BookScoresEnabled)
            {
                _logger.LogInformation("Book scores: disabled in the plugin configuration; nothing to do.");
                progress.Report(100);
                return;
            }

            if (!await _service.RunAsync(progress, cancellationToken).ConfigureAwait(false))
            {
                _logger.LogInformation("Book scores: a refresh is already running; skipped.");
            }

            progress.Report(100);
        }
    }
}
