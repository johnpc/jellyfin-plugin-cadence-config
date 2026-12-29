using System;

namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>The result of a batch add: the outcome, and the caller's whole shelf when saved.</summary>
    public sealed class ShelfAddManyResult
    {
        /// <summary>Initializes a new instance of the <see cref="ShelfAddManyResult"/> class.</summary>
        /// <param name="outcome">What happened.</param>
        /// <param name="shelf">The caller's shelf after the write, most recently added first (empty unless <see cref="ShelfAddManyOutcome.Saved"/>).</param>
        public ShelfAddManyResult(ShelfAddManyOutcome outcome, ShelfEntry[]? shelf)
        {
            Outcome = outcome;
            Shelf = shelf ?? Array.Empty<ShelfEntry>();
        }

        /// <summary>Gets what happened.</summary>
        public ShelfAddManyOutcome Outcome { get; }

        /// <summary>Gets the caller's shelf after the write (empty when nothing was saved).</summary>
        public ShelfEntry[] Shelf { get; }
    }
}
