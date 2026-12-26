using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.CadenceConfig.AppleMusic
{
    /// <summary>
    /// Parses an Apple Music playlist reference to its catalog id. Accepts a bare id
    /// (<c>pl.f4d106fed2bd41149aaacabb233eb5eb</c>, or <c>pl.u-...</c> for one a user shared) and a
    /// <c>music.apple.com</c> link containing one.
    /// </summary>
    public static class AppleMusicPlaylistId
    {
        private static readonly Regex Reference = new(
            @"^(?:(?:https?://)?(?:[a-z]+\.)?music\.apple\.com/(?:[^?#]*/)?)?(pl\.[A-Za-z0-9-]+)/?(?:[?#].*)?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>Extracts the playlist id.</summary>
        /// <param name="input">An Apple Music playlist link or a bare catalog id.</param>
        /// <returns>The id, or null when the input is not an Apple Music catalog playlist.</returns>
        public static string? Parse(string? input)
        {
            var match = Reference.Match((input ?? string.Empty).Trim());
            return match.Success ? match.Groups[1].Value : null;
        }
    }
}
