namespace Jellyfin.Plugin.CadenceConfig.Ratings
{
    /// <summary>What happened to a rating write.</summary>
    public enum RateOutcome
    {
        /// <summary>The rating was stored (new or replaced).</summary>
        Saved,

        /// <summary>The rating was not a whole number of stars between 1 and 5.</summary>
        InvalidRating,

        /// <summary>The item id was not a Jellyfin item id (a GUID).</summary>
        InvalidItem,
    }
}
