using System;
using Jellyfin.Plugin.CadenceConfig.Configuration;

namespace Jellyfin.Plugin.CadenceConfig.AppleMusic
{
    /// <summary>
    /// The server admin's own Apple Music API credentials, entered on the plugin's configuration page.
    /// Nothing ships with the plugin: without all three key fields the plugin does not use Apple Music.
    /// </summary>
    /// <param name="TeamId">The 10-character Apple Developer team id (the token's issuer).</param>
    /// <param name="KeyId">The 10-character id of the MusicKit private key.</param>
    /// <param name="PrivateKey">The contents of the key's .p8 file.</param>
    /// <param name="Storefront">The two-letter Apple Music storefront to read, e.g. <c>us</c>.</param>
    public sealed record AppleMusicCredentials(string TeamId, string KeyId, string PrivateKey, string Storefront)
    {
        private const string DefaultStorefront = "us";

        /// <summary>Gets a value indicating whether every field needed to sign a token is present.</summary>
        public bool IsComplete => TeamId.Length > 0 && KeyId.Length > 0 && PrivateKey.Length > 0;

        /// <summary>Reads the credentials from the plugin configuration, trimmed.</summary>
        /// <param name="config">The plugin configuration.</param>
        /// <returns>The credentials, possibly incomplete.</returns>
        public static AppleMusicCredentials FromConfiguration(PluginConfiguration config)
        {
            ArgumentNullException.ThrowIfNull(config);
            var storefront = Clean(config.AppleMusicStorefront);
            return new AppleMusicCredentials(
                Clean(config.AppleMusicTeamId),
                Clean(config.AppleMusicKeyId),
                Clean(config.AppleMusicPrivateKey),
                storefront.Length == 0 ? DefaultStorefront : storefront.ToLowerInvariant());
        }

        /// <summary>Describes the credentials without the private key, so logging them is safe.</summary>
        /// <returns>The non-secret fields.</returns>
        public override string ToString() => $"team {TeamId}, key {KeyId}, storefront {Storefront}";

        private static string Clean(string? value) => (value ?? string.Empty).Trim();
    }
}
