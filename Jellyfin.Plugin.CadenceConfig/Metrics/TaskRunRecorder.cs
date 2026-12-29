using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>
    /// Wraps a scheduled task's run so the four tasks record runs, outcome, duration and last success
    /// the same way without repeating the try/catch. Exceptions propagate unchanged after being counted.
    /// </summary>
    public static class TaskRunRecorder
    {
        /// <summary>The <c>task</c> label of the playlist sync.</summary>
        public const string DeezerSync = "deezer_sync";

        /// <summary>The <c>task</c> label of the community score refresh.</summary>
        public const string BookScores = "book_scores";

        /// <summary>The <c>task</c> label of the playlist cover generator.</summary>
        public const string PlaylistCovers = "playlist_covers";

        /// <summary>The <c>task</c> label of the Storyteller position pull.</summary>
        public const string StorytellerSync = "storyteller_sync";

        /// <summary>Runs the body and records how it went.</summary>
        /// <param name="metrics">Where to record.</param>
        /// <param name="task">The <c>task</c> label.</param>
        /// <param name="body">The task's work.</param>
        /// <param name="now">The clock (for the last-success stamp).</param>
        /// <returns>A task that completes (or faults) as the body does.</returns>
        public static async Task RunAsync(IMetrics metrics, string task, Func<Task> body, Func<DateTimeOffset> now)
        {
            ArgumentNullException.ThrowIfNull(body);
            ArgumentNullException.ThrowIfNull(now);
            var started = Stopwatch.GetTimestamp();
            try
            {
                await body().ConfigureAwait(false);
                Record(metrics, task, TaskRunOutcome.Ok, Stopwatch.GetElapsedTime(started), now());
            }
            catch (OperationCanceledException)
            {
                Record(metrics, task, TaskRunOutcome.Cancelled, Stopwatch.GetElapsedTime(started), now());
                throw;
            }
            catch (Exception)
            {
                Record(metrics, task, TaskRunOutcome.Error, Stopwatch.GetElapsedTime(started), now());
                throw;
            }
        }

        /// <summary>Records one finished run.</summary>
        /// <param name="metrics">Where to record.</param>
        /// <param name="task">The <c>task</c> label.</param>
        /// <param name="outcome">How it ended.</param>
        /// <param name="duration">How long it took.</param>
        /// <param name="finished">When it ended (stamped as last success when ok).</param>
        public static void Record(IMetrics metrics, string task, TaskRunOutcome outcome, TimeSpan duration, DateTimeOffset finished)
        {
            ArgumentNullException.ThrowIfNull(metrics);
            metrics.Increment(CadenceMetrics.TaskRuns, task, MetricLabels.Lower(outcome));
            metrics.SetGauge(CadenceMetrics.TaskLastDuration, duration.TotalSeconds, task);
            if (outcome == TaskRunOutcome.Ok)
            {
                metrics.SetGauge(CadenceMetrics.TaskLastSuccess, finished.ToUnixTimeSeconds(), task);
            }
        }
    }
}
