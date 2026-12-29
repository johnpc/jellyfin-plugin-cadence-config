using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary><c>POST /Cadence/Rum</c> body: <c>{ "events": [ { "name": "…", "count": 1 } ] }</c>.</summary>
    public sealed class RumRequest
    {
        /// <summary>Gets or sets the events (at most <see cref="RumIngest.MaxEvents"/>).</summary>
        public IReadOnlyList<RumEvent>? Events { get; set; }
    }
}
