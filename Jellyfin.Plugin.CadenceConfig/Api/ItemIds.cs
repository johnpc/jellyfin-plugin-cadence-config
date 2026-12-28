using System;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// How ids arrive on the wire: Jellyfin writes item ids as 32 hex digits, clients may send them
    /// dashed, and the empty GUID is never a real item. One parse for every <c>/Cadence/Books</c> route.
    /// </summary>
    public static class ItemIds
    {
        /// <summary>Parses an id as sent (32-hex or dashed); null for anything else, including the empty GUID.</summary>
        /// <param name="raw">The id as sent.</param>
        /// <returns>The id, or null.</returns>
        public static Guid? Parse(string? raw)
        {
            return Guid.TryParse(raw, out var id) && id != Guid.Empty ? id : null;
        }
    }
}
