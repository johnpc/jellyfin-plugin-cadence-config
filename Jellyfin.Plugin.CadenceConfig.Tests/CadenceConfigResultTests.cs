using System.Text.Json;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Config;
using Jellyfin.Plugin.CadenceConfig.Configuration;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class CadenceConfigResultTests
    {
        [Fact]
        public void FromConfiguration_CopiesNonSecretUrls()
        {
            var config = new PluginConfiguration
            {
                MarlinUrl = "https://marlin.example.com",
                SignupUrl = "https://signup.example.com",
                CastReceiverAppId = "A1B2C3D4",
            };

            var result = CadenceConfigResult.FromConfiguration(config);

            result.MarlinUrl.Should().Be("https://marlin.example.com");
            result.SignupUrl.Should().Be("https://signup.example.com");
            result.CastReceiverAppId.Should().Be("A1B2C3D4");
        }

        [Fact]
        public void FromConfiguration_NeverExposesTheLidarrApiKey()
        {
            var config = new PluginConfiguration
            {
                LidarrUrl = "http://localhost:8686",
                LidarrApiKey = "super-secret-key",
            };

            var result = CadenceConfigResult.FromConfiguration(config);

            // The DTO has no field for the key at all; the only Lidarr signal is the boolean.
            result.LidarrProxy.Should().BeTrue();
        }

        [Fact]
        public void FromConfiguration_LidarrProxyFalse_WhenUrlMissing()
        {
            var config = new PluginConfiguration { LidarrUrl = string.Empty, LidarrApiKey = "key" };
            CadenceConfigResult.FromConfiguration(config).LidarrProxy.Should().BeFalse();
        }

        [Fact]
        public void FromConfiguration_LidarrProxyFalse_WhenKeyMissing()
        {
            var config = new PluginConfiguration { LidarrUrl = "http://localhost:8686", LidarrApiKey = "  " };
            CadenceConfigResult.FromConfiguration(config).LidarrProxy.Should().BeFalse();
        }

        [Fact]
        public void FromConfiguration_DefaultsAreEmpty()
        {
            var result = CadenceConfigResult.FromConfiguration(new PluginConfiguration());

            result.MarlinUrl.Should().BeEmpty();
            result.SignupUrl.Should().BeEmpty();
            result.CastReceiverAppId.Should().BeEmpty();
            result.LidarrProxy.Should().BeFalse();
        }

        [Fact]
        public void Telemetry_FollowsTheMetricsGate_AndReadsOffByDefault()
        {
            CadenceConfigResult.FromConfiguration(new PluginConfiguration()).Telemetry.Should().BeFalse();
            CadenceConfigResult.FromConfiguration(new PluginConfiguration(), telemetry: false).Telemetry.Should().BeFalse();
            CadenceConfigResult.FromConfiguration(new PluginConfiguration(), telemetry: true).Telemetry.Should().BeTrue();

            // Explicit on the wire either way: the client only reports when it reads true.
            JsonSerializer.Serialize(CadenceConfigResult.FromConfiguration(new PluginConfiguration())).Should().Contain("\"Telemetry\":false");
            JsonSerializer.Serialize(CadenceConfigResult.FromConfiguration(new PluginConfiguration(), telemetry: true)).Should().Contain("\"Telemetry\":true");
        }

        [Fact]
        public void FromConfiguration_DeezerImportAlwaysAvailable()
        {
            // Deezer's public API needs no config, so the endpoint exists whenever the plugin does.
            CadenceConfigResult.FromConfiguration(new PluginConfiguration()).DeezerImport.Should().BeTrue();
        }

        [Fact]
        public void AppleMusicImport_FollowsTheCredentials_AndNeverCarriesThem()
        {
            CadenceConfigResult.FromConfiguration(new PluginConfiguration()).AppleMusicImport.Should().BeFalse();

            var result = CadenceConfigResult.FromConfiguration(new PluginConfiguration
            {
                AppleMusicTeamId = "team-secret",
                AppleMusicKeyId = "key-secret",
                AppleMusicPrivateKey = "p8-secret",
            });

            result.AppleMusicImport.Should().BeTrue();
            JsonSerializer.Serialize(result).Should().NotContain("secret");
        }

        [Fact]
        public void FromConfiguration_ReportsRetiredHomeAndAudiobooksEndpointsOff()
        {
            // GET /Cadence/Home and GET /Cadence/Audiobooks were removed. Clients in the wild only
            // take those plugin paths on an explicit true, so both flags must read false.
            var result = CadenceConfigResult.FromConfiguration(new PluginConfiguration
            {
                LidarrUrl = "http://localhost:8686",
                LidarrApiKey = "key",
                MusicGrabberUrl = "https://musicgrabber.example.com",
                MusicGrabberApiKey = "key",
            });

            result.HomeShelves.Should().BeFalse();
            result.Audiobooks.Should().BeFalse();
        }

        [Fact]
        public void ConfigResponse_SerializesRetiredFlagsAsExplicitFalse()
        {
            // Old iOS decodes a missing key as false and the old web app treats anything but true
            // as off — emitting an explicit false satisfies both, on the real JSON wire shape.
            var json = JsonSerializer.Serialize(CadenceConfigResult.FromConfiguration(new PluginConfiguration()));

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("HomeShelves").GetBoolean().Should().BeFalse();
            doc.RootElement.GetProperty("Audiobooks").GetBoolean().Should().BeFalse();
            doc.RootElement.GetProperty("DeezerImport").GetBoolean().Should().BeTrue();
        }

        [Fact]
        public void ConfigResponse_NeverCarriesAnApiKey()
        {
            // Every signed-in user can read /Cadence/Config, so no credential may ride in it: the
            // Music Grabber key used to, which let any user drive the grabber directly.
            var config = new PluginConfiguration
            {
                LidarrUrl = "http://localhost:8686",
                LidarrApiKey = "lidarr-secret-key",
                MusicGrabberUrl = "https://musicgrabber.example.com",
                MusicGrabberApiKey = "grabber-secret-key",
            };

            var json = JsonSerializer.Serialize(CadenceConfigResult.FromConfiguration(config));

            json.Should().NotContain("lidarr-secret-key");
            json.Should().NotContain("grabber-secret-key");
            json.Should().NotContainEquivalentOf("ApiKey");
            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("MusicGrabberUrl").GetString().Should().Be("https://musicgrabber.example.com");
            doc.RootElement.GetProperty("LidarrProxy").GetBoolean().Should().BeTrue();
        }

        [Fact]
        public void FromConfiguration_MusicGrabberDefaultsEmpty()
        {
            var result = CadenceConfigResult.FromConfiguration(new PluginConfiguration());

            result.MusicGrabberUrl.Should().BeEmpty();
        }

        [Fact]
        public void FromConfiguration_StorytellerFlag_FollowsTheUrl_AndNeverCarriesTokens()
        {
            CadenceConfigResult.FromConfiguration(new PluginConfiguration()).Storyteller.Should().BeFalse();

            var config = new PluginConfiguration
            {
                StorytellerUrl = "http://192.168.7.211:8001",
                StorytellerLinks = new[] { new Storyteller.StorytellerLink { Username = "john", Token = "secret-token" } },
            };
            var result = CadenceConfigResult.FromConfiguration(config);

            result.Storyteller.Should().BeTrue();
            JsonSerializer.Serialize(result).Should().NotContain("secret-token").And.NotContain("john");
        }

        [Fact]
        public void BookRatings_IsAlwaysAdvertised_NoConfigNeeded()
        {
            var result = CadenceConfigResult.FromConfiguration(new PluginConfiguration());

            result.BookRatings.Should().BeTrue();
            JsonSerializer.Serialize(result).Should().Contain("\"BookRatings\":true");
        }

        [Fact]
        public void FromConfiguration_BookScoresFollowsTheSwitch_AndNeverExposesTheHardcoverToken()
        {
            CadenceConfigResult.FromConfiguration(new PluginConfiguration()).BookScores.Should().BeTrue("on by default — Open Library needs no key");
            CadenceConfigResult.FromConfiguration(new PluginConfiguration { BookScoresEnabled = false, HardcoverApiToken = "hc_secret" }).BookScores.Should().BeFalse();

            var json = JsonSerializer.Serialize(CadenceConfigResult.FromConfiguration(new PluginConfiguration { HardcoverApiToken = "hc_secret" }));
            json.Should().NotContain("hc_secret").And.NotContain("Hardcover");
        }

        [Fact]
        public void BookBookmarks_IsAlwaysAdvertised_NoConfigNeeded()
        {
            var result = CadenceConfigResult.FromConfiguration(new PluginConfiguration());

            result.BookBookmarks.Should().BeTrue();
            JsonSerializer.Serialize(result).Should().Contain("\"BookBookmarks\":true");
        }

        [Fact]
        public void BookShelf_IsAlwaysAdvertised_NoConfigNeeded()
        {
            var result = CadenceConfigResult.FromConfiguration(new PluginConfiguration());

            result.BookShelf.Should().BeTrue();
            JsonSerializer.Serialize(result).Should().Contain("\"BookShelf\":true");
        }

        [Fact]
        public void BookCommunity_IsAlwaysAdvertised_NoConfigNeeded()
        {
            // The feed is built from this server's own play state, ratings and shelves; nothing to configure.
            var result = CadenceConfigResult.FromConfiguration(new PluginConfiguration());

            result.BookCommunity.Should().BeTrue();
            JsonSerializer.Serialize(result).Should().Contain("\"BookCommunity\":true");
        }

        [Fact]
        public void Discover_IsAlwaysAdvertised_NoConfigNeeded()
        {
            // Discover reads Deezer's public catalog (no key); Follow/Add are gated by their own flags.
            var result = CadenceConfigResult.FromConfiguration(new PluginConfiguration());

            result.Discover.Should().BeTrue();
            JsonSerializer.Serialize(result).Should().Contain("\"Discover\":true");
        }

        [Fact]
        public void BookDiscover_IsAlwaysAdvertised_BookGrabFollowsTheUrl_WhichIsNeverSent()
        {
            var without = CadenceConfigResult.FromConfiguration(new PluginConfiguration());
            without.BookDiscover.Should().BeTrue("Open Library needs no key");
            without.BookGrab.Should().BeFalse();

            var with = CadenceConfigResult.FromConfiguration(new PluginConfiguration { BookGrabUrl = "http://10.0.0.14:3333" });
            with.BookGrab.Should().BeTrue();
            CadenceConfigResult.FromConfiguration(new PluginConfiguration { BookGrabUrl = "  " }).BookGrab.Should().BeFalse();

            var json = JsonSerializer.Serialize(with);
            json.Should().Contain("\"BookDiscover\":true").And.Contain("\"BookGrab\":true").And.NotContain("10.0.0.14", "BookGrab has no auth, so its URL stays server-side");
        }
    }
}
