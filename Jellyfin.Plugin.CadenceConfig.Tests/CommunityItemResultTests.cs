using System;
using System.Text.Json;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Community;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class CommunityItemResultTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private static readonly Guid Book = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6");

        private static CommunityItem Item(CommunityKind kind, Guid[] users, string? userName = null, int? rating = null) =>
            new(kind, new CommunityBook(Book, "Hogfather", "Terry Pratchett", new[] { Book }), users, userName, rating, new DateTimeOffset(2026, 12, 28, 7, 30, 0, TimeSpan.FromHours(-5)));

        [Fact]
        public void From_WritesTheKindAsAWord_TheIdAs32Hex_AndAtAsRoundTripUtc()
        {
            var result = CommunityItemResult.From(Item(CommunityKind.Finished, new[] { Alice, Bob }), Guid.NewGuid());

            result.Kind.Should().Be("Finished");
            result.ItemId.Should().Be("3fa85f6457174562b3fc2c963f66afa6");
            result.Title.Should().Be("Hogfather");
            result.Author.Should().Be("Terry Pratchett");
            result.Readers.Should().Be(2);
            result.UserName.Should().BeNull();
            result.Rating.Should().BeNull();
            result.At.Should().Be("2026-12-28T12:30:00.0000000+00:00");
            result.Mine.Should().BeFalse();
        }

        [Fact]
        public void From_StampsMine_WhenTheCallerIsBehindTheItem()
        {
            CommunityItemResult.From(Item(CommunityKind.Reading, new[] { Alice, Bob }), Bob).Mine.Should().BeTrue();
            CommunityItemResult.From(Item(CommunityKind.Rated, new[] { Alice }, "alice", 4), Alice).Mine.Should().BeTrue();
            CommunityItemResult.From(Item(CommunityKind.Rated, new[] { Alice }, "alice", 4), Bob).Mine.Should().BeFalse();
        }

        [Fact]
        public void From_CarriesUserNameAndRating_ForRatedAndShelved()
        {
            var rated = CommunityItemResult.From(Item(CommunityKind.Rated, new[] { Alice }, "alice", 4), Bob);
            rated.Kind.Should().Be("Rated");
            rated.UserName.Should().Be("alice");
            rated.Rating.Should().Be(4);
            rated.Readers.Should().Be(1);

            var shelved = CommunityItemResult.From(Item(CommunityKind.Shelved, new[] { Alice }, "alice"), Bob);
            shelved.Kind.Should().Be("Shelved");
            shelved.UserName.Should().Be("alice");
            shelved.Rating.Should().BeNull();
        }

        [Fact]
        public void Result_SerializesWithTheContractsPropertyNames()
        {
            var result = new CommunityResult { Items = new[] { CommunityItemResult.From(Item(CommunityKind.Shelved, new[] { Alice }, "alice"), Alice) } };

            var json = JsonSerializer.Serialize(result);

            // System.Text.Json escapes '+' as \u002B by default; the client's JSON.parse reads it back as '+'.
            json.Should().Be("{\"Items\":[{\"Kind\":\"Shelved\",\"ItemId\":\"3fa85f6457174562b3fc2c963f66afa6\",\"Title\":\"Hogfather\",\"Author\":\"Terry Pratchett\",\"Readers\":1,\"UserName\":\"alice\",\"Rating\":null,\"At\":\"2026-12-28T12:30:00.0000000\\u002B00:00\",\"Mine\":true}]}");
            new CommunityResult().Items.Should().BeEmpty();
        }

        [Fact]
        public void From_RefusesNull()
        {
            var act = () => CommunityItemResult.From(null!, Alice);
            act.Should().Throw<ArgumentNullException>();
        }
    }
}
