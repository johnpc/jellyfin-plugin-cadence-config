namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>The normalised keys of one library title (see <see cref="TitleNormalizer.Keys"/>).</summary>
    /// <param name="Full">The whole title's key.</param>
    /// <param name="Head">The key of the part before a ":" / " - " subtitle, or empty.</param>
    /// <param name="Tail">The key of the part after it, or empty.</param>
    /// <param name="TailDescribes">True when the raw tail reads as a blurb about the head ("A Novel", "An Ana and Din Mystery",
    /// "Foundation, Book 1") rather than as a book inside a series ("The Wheel of Time: The Eye of the World"), so the head alone may
    /// stand for the book.</param>
    public sealed record TitleKeys(string Full, string Head, string Tail, bool TailDescribes = false);
}
