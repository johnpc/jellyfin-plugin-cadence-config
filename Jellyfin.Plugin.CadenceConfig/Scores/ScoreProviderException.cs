using System;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>A provider request failed. <see cref="RetryAfter"/> is set when the provider asked us to slow down.</summary>
    public sealed class ScoreProviderException : Exception
    {
        /// <summary>Initializes a new instance of the <see cref="ScoreProviderException"/> class.</summary>
        public ScoreProviderException()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ScoreProviderException"/> class.</summary>
        /// <param name="message">The message.</param>
        public ScoreProviderException(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ScoreProviderException"/> class.</summary>
        /// <param name="message">The message.</param>
        /// <param name="innerException">The cause.</param>
        public ScoreProviderException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ScoreProviderException"/> class for a rate limit.</summary>
        /// <param name="message">The message.</param>
        /// <param name="retryAfter">How long the provider asked us to wait.</param>
        public ScoreProviderException(string message, TimeSpan retryAfter)
            : base(message)
        {
            RetryAfter = retryAfter;
        }

        /// <summary>Gets how long to wait before trying the provider again, when it said so (HTTP 429).</summary>
        public TimeSpan? RetryAfter { get; }
    }
}
