using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>
    /// One audiobook as the Cadence client sees it: its parts grouped by a shared album tag (a loose file is a
    /// book of its own), identified by its first part — the id the client, the shelf and the ratings all use.
    /// </summary>
    /// <param name="ItemId">The first part's item id (the book's id on the wire).</param>
    /// <param name="Title">The album tag, or the item name for a loose file.</param>
    /// <param name="Author">The author, or null.</param>
    /// <param name="PartIds">Every part's item id, in play order.</param>
    public sealed record CommunityBook(Guid ItemId, string Title, string? Author, IReadOnlyList<Guid> PartIds);
}
