using System;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.CadenceConfig.AppleMusic
{
    /// <summary>
    /// Signs Apple Music developer tokens: a JWT with an ES256 signature from the admin's MusicKit key.
    /// </summary>
    public static class AppleMusicToken
    {
        private static readonly Regex PemNoise = new(
            @"-----[^-]+-----|\s",
            RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>Creates a signed developer token.</summary>
        /// <param name="credentials">The admin's credentials.</param>
        /// <param name="issuedAt">When the token starts being valid.</param>
        /// <param name="expiresAt">When the token stops being valid (Apple allows at most six months).</param>
        /// <returns>The compact JWT.</returns>
        /// <exception cref="FormatException">The private key is not base64 text.</exception>
        /// <exception cref="CryptographicException">The private key is not a usable EC key.</exception>
        public static string Create(AppleMusicCredentials credentials, DateTimeOffset issuedAt, DateTimeOffset expiresAt)
        {
            ArgumentNullException.ThrowIfNull(credentials);
            var header = Encode(new { alg = "ES256", kid = credentials.KeyId });
            var claims = Encode(new
            {
                iss = credentials.TeamId,
                iat = issuedAt.ToUnixTimeSeconds(),
                exp = expiresAt.ToUnixTimeSeconds(),
            });
            var unsigned = $"{header}.{claims}";

            // Read the base64 body directly: pasting a .p8 into a form field can lose its line breaks,
            // which a strict PEM reader rejects.
            using var key = ECDsa.Create();
            key.ImportPkcs8PrivateKey(Convert.FromBase64String(PemNoise.Replace(credentials.PrivateKey, string.Empty)), out _);
            var signature = key.SignData(Encoding.ASCII.GetBytes(unsigned), HashAlgorithmName.SHA256);
            return $"{unsigned}.{Base64Url.EncodeToString(signature)}";
        }

        private static string Encode<T>(T value) => Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(value));
    }
}
