using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>Which catalog a Discover book came from — named on every card so the client can say "Trending on Hardcover". Serialized by name.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum BookSource
    {
        /// <summary>Hardcover (api.hardcover.app, the admin's token): readers, ratings, genres, audiobook flag.</summary>
        Hardcover,

        /// <summary>Open Library (openlibrary.org, no key): the fallback when no Hardcover token is set or Hardcover failed.</summary>
        OpenLibrary,
    }
}
