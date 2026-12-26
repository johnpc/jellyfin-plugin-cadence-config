using System;
using System.Buffers.Text;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.AppleMusic;
using Jellyfin.Plugin.CadenceConfig.Configuration;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class AppleMusicApiTests
    {
        private const string Path = "/v1/catalog/us/test";

        [Fact]
        public void Token_IsSignedByTheKey_AndCarriesTheTeamAndKeyIds()
        {
            var apple = new AppleMusicFixture();

            var parts = AppleMusicToken.Create(apple.Credentials, apple.Now, apple.Now.AddHours(1)).Split('.');

            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(apple.PublicKey, out _);
            key.VerifyData(Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"), Base64Url.DecodeFromChars(parts[2]), HashAlgorithmName.SHA256)
                .Should().BeTrue();
            using var header = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[0]));
            header.RootElement.GetProperty("alg").GetString().Should().Be("ES256");
            header.RootElement.GetProperty("kid").GetString().Should().Be("KEY");
            using var claims = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[1]));
            claims.RootElement.GetProperty("iss").GetString().Should().Be("TEAM");
            claims.RootElement.GetProperty("exp").GetInt64().Should().Be(apple.Now.AddHours(1).ToUnixTimeSeconds());
        }

        [Fact]
        public void Token_AcceptsAKeyThatLostItsLineBreaks()
        {
            var apple = new AppleMusicFixture();
            var flattened = apple.Credentials with { PrivateKey = apple.Credentials.PrivateKey.ReplaceLineEndings(" ") };

            AppleMusicToken.Create(flattened, apple.Now, apple.Now.AddHours(1)).Split('.').Should().HaveCount(3);
        }

        [Fact]
        public async Task Get_SendsABearerToken_AndReusesItUntilItNearsExpiry()
        {
            var apple = new AppleMusicFixture();
            apple.Bodies[Path] = "{}";
            var api = apple.Api();

            (await api.GetCatalogAsync("test", CancellationToken.None)).Should().Be("{}");
            await api.GetCatalogAsync("test", CancellationToken.None);
            apple.Now = apple.Now.AddHours(11.5);
            await api.GetCatalogAsync("test", CancellationToken.None);

            var tokens = apple.Requests.Select(r => r.Headers.Authorization!.Parameter).ToList();
            apple.Requests[0].Headers.Authorization!.Scheme.Should().Be("Bearer");
            tokens[1].Should().Be(tokens[0]);
            tokens[2].Should().NotBe(tokens[0]);
        }

        [Fact]
        public async Task Get_PicksUpChangedCredentialsWithoutARestart()
        {
            var apple = new AppleMusicFixture();
            var api = apple.Api();
            await api.GetCatalogAsync("test", CancellationToken.None);

            apple.Credentials = apple.Credentials with { KeyId = "OTHER", Storefront = "gb" };
            await api.GetCatalogAsync("test", CancellationToken.None);

            apple.Requests[1].RequestUri!.AbsolutePath.Should().Be("/v1/catalog/gb/test");
            apple.Requests[1].Headers.Authorization!.Parameter.Should().NotBe(apple.Requests[0].Headers.Authorization!.Parameter);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not a key!")]
        [InlineData("bm90IGEga2V5")]
        public async Task Get_MakesNoRequestWithoutAUsableKey(string privateKey)
        {
            var apple = new AppleMusicFixture();
            apple.Credentials = apple.Credentials with { PrivateKey = privateKey };

            (await apple.Api().GetCatalogAsync("test", CancellationToken.None)).Should().BeNull();

            apple.Requests.Should().BeEmpty();
        }

        [Fact]
        public async Task Get_ReturnsNullOnAnErrorStatusOrANetworkFailure()
        {
            var apple = new AppleMusicFixture();
            (await apple.Api().GetCatalogAsync("missing", CancellationToken.None)).Should().BeNull();

            apple.Offline = true;
            (await apple.Api().GetCatalogAsync("test", CancellationToken.None)).Should().BeNull();
        }

        [Fact]
        public void Credentials_AreEmptyByDefault_AndTrimmedWhenSet()
        {
            var defaults = AppleMusicCredentials.FromConfiguration(new PluginConfiguration());
            defaults.IsComplete.Should().BeFalse("no key ships with the plugin");
            defaults.Storefront.Should().Be("us");

            var set = AppleMusicCredentials.FromConfiguration(new PluginConfiguration
            {
                AppleMusicTeamId = " TEAM ",
                AppleMusicKeyId = "KEY\n",
                AppleMusicPrivateKey = "secret",
                AppleMusicStorefront = " GB ",
            });
            set.IsComplete.Should().BeTrue();
            set.TeamId.Should().Be("TEAM");
            set.KeyId.Should().Be("KEY");
            set.Storefront.Should().Be("gb");
            set.ToString().Should().NotContain("secret");
        }
    }
}
