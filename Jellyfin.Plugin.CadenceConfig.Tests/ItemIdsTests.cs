using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Api;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class ItemIdsTests
    {
        [Fact]
        public void Parse_AcceptsHexAndDashed_RejectsJunkAndTheEmptyGuid()
        {
            var id = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6");

            ItemIds.Parse("3fa85f6457174562b3fc2c963f66afa6").Should().Be(id);
            ItemIds.Parse(id.ToString("D")).Should().Be(id);
            ItemIds.Parse("not-an-id").Should().BeNull();
            ItemIds.Parse(Guid.Empty.ToString("N")).Should().BeNull();
            ItemIds.Parse(string.Empty).Should().BeNull();
            ItemIds.Parse(null).Should().BeNull();
        }
    }
}
