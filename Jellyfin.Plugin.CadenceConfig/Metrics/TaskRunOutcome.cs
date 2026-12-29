namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>How a scheduled task run ended — the <c>outcome</c> label.</summary>
    public enum TaskRunOutcome
    {
        /// <summary>Completed.</summary>
        Ok,

        /// <summary>Threw.</summary>
        Error,

        /// <summary>Cancelled (Jellyfin stopping, or the admin cancelling the task).</summary>
        Cancelled,
    }
}
