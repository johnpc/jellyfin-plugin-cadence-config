namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>The result of adding one book to a shelf: the outcome, and the entry now on the shelf when there is one.</summary>
    public sealed class ShelfAddResult
    {
        /// <summary>Initializes a new instance of the <see cref="ShelfAddResult"/> class.</summary>
        /// <param name="outcome">What happened.</param>
        /// <param name="entry">The entry on the shelf (for <see cref="ShelfAddOutcome.Added"/> and <see cref="ShelfAddOutcome.AlreadyOnShelf"/>).</param>
        public ShelfAddResult(ShelfAddOutcome outcome, ShelfEntry? entry)
        {
            Outcome = outcome;
            Entry = entry;
        }

        /// <summary>Gets what happened.</summary>
        public ShelfAddOutcome Outcome { get; }

        /// <summary>Gets the entry on the shelf, or null when the item id was invalid.</summary>
        public ShelfEntry? Entry { get; }
    }
}
