using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>One <see cref="NewReleasesScan"/> refresh's outcome.</summary>
    /// <param name="At">When it finished.</param>
    /// <param name="Books">The recent books gathered (this year and last).</param>
    /// <param name="Authors">How many authors were actually read.</param>
    /// <param name="Complete">Whether every author was read.</param>
    public sealed record NewReleasesScanResult(DateTimeOffset At, IReadOnlyList<CatalogBook> Books, int Authors, bool Complete);
}
