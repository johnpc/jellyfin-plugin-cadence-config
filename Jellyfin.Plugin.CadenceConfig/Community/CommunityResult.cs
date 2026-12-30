using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>The answer to <c>GET /Cadence/Books/Discover/Community</c>.</summary>
    public sealed class CommunityResult
    {
        /// <summary>Gets or sets the items, newest first (at most <see cref="CommunityFeed.MaxItems"/>).</summary>
        public IReadOnlyList<CommunityItemResult> Items { get; set; } = Array.Empty<CommunityItemResult>();
    }
}
