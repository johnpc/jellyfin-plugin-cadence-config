using System;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class TaskRunRecorderTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
        private readonly MetricsRegistry _metrics = new(CadenceMetrics.All);

        [Fact]
        public async Task ASuccessfulRun_CountsOk_StampsLastSuccess_AndKeepsTheDuration()
        {
            await TaskRunRecorder.RunAsync(_metrics, TaskRunRecorder.DeezerSync, () => Task.CompletedTask, () => Now);

            var text = _metrics.Render();
            text.Should().Contain("cadence_task_runs_total{task=\"deezer_sync\",outcome=\"ok\"} 1\n")
                .And.Contain("cadence_task_last_success_timestamp_seconds{task=\"deezer_sync\"} 1798545600\n")
                .And.Contain("cadence_task_last_duration_seconds{task=\"deezer_sync\"} ");
        }

        [Fact]
        public async Task AFailingRun_CountsError_RethrowsUnchanged_AndLeavesLastSuccessAlone()
        {
            await FluentActions.Invoking(() => TaskRunRecorder.RunAsync(_metrics, TaskRunRecorder.BookScores, () => throw new InvalidOperationException("boom"), () => Now))
                .Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");

            var text = _metrics.Render();
            text.Should().Contain("cadence_task_runs_total{task=\"book_scores\",outcome=\"error\"} 1\n")
                .And.Contain("cadence_task_last_duration_seconds{task=\"book_scores\"} ")
                .And.NotContain("cadence_task_last_success_timestamp_seconds{task=\"book_scores\"}");
        }

        [Fact]
        public async Task ACancelledRun_CountsCancelled()
        {
            await FluentActions.Invoking(() => TaskRunRecorder.RunAsync(_metrics, TaskRunRecorder.StorytellerSync, () => throw new OperationCanceledException(), () => Now))
                .Should().ThrowAsync<OperationCanceledException>();

            _metrics.Render().Should().Contain("cadence_task_runs_total{task=\"storyteller_sync\",outcome=\"cancelled\"} 1\n");
        }

        [Fact]
        public void Record_UsesTheContractTaskNames()
        {
            TaskRunRecorder.Record(_metrics, TaskRunRecorder.PlaylistCovers, TaskRunOutcome.Ok, TimeSpan.FromSeconds(1.5), Now);

            TaskRunRecorder.DeezerSync.Should().Be("deezer_sync");
            TaskRunRecorder.BookScores.Should().Be("book_scores");
            TaskRunRecorder.PlaylistCovers.Should().Be("playlist_covers");
            TaskRunRecorder.StorytellerSync.Should().Be("storyteller_sync");
            _metrics.Render().Should().Contain("cadence_task_last_duration_seconds{task=\"playlist_covers\"} 1.5\n");
        }
    }
}
