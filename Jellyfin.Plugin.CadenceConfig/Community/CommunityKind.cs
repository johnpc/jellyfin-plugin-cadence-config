namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>What a "From the community" item reports about a book.</summary>
    public enum CommunityKind
    {
        /// <summary>One or more readers have played every part of the book.</summary>
        Finished,

        /// <summary>One or more readers have started the book (a saved position or a played part) but not finished it.</summary>
        Reading,

        /// <summary>One reader gave the book a star rating.</summary>
        Rated,

        /// <summary>One reader put the book on their bookshelf without having started it.</summary>
        Shelved,
    }
}
